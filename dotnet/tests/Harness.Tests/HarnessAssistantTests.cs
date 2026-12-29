using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Xunit;

public class HarnessAssistantTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Notes stay in memory, so the tests don't write agent-file-memory folders
    private readonly InMemoryAgentFileStore _files = new();

    private static AIContent[] Says(params string[] pieces) =>
        [.. pieces.Select(piece => new TextContent(piece))];

    private static AIContent[] CallsTool(string name, string argument, object value) =>
        [new FunctionCallContent("call-1", name,
            new Dictionary<string, object?> { [argument] = value })];

    // Streams one turn, the way Program.cs does, and returns the pieces that have text
    private static async Task<List<string>> Send(AIAgent agent, AgentSession session, string input)
    {
        List<string> pieces = [];
        await foreach (var update in agent.RunStreamingAsync(input, session, cancellationToken: Ct))
        {
            if (update.Text.Length > 0)
            {
                pieces.Add(update.Text);
            }
        }

        return pieces;
    }

    [Fact]
    public async Task The_model_is_offered_harness_tools_but_not_web_search()
    {
        var model = new ScriptedChatClient(Says("Hello."));
        var agent = HarnessAssistant.Create(model, _files);

        await Send(agent, await agent.CreateSessionAsync(Ct), "Hi");

        var tools = Assert.Single(model.Calls).Options!.Tools!;
        Assert.DoesNotContain(tools, tool => tool is HostedWebSearchTool);
        var names = tools.Select(tool => tool.Name).ToList();
        Assert.Contains("todos_add", names);
        Assert.Contains("mode_set", names);
        Assert.Contains("file_memory_write", names);
    }

    [Fact]
    public async Task The_reply_arrives_in_pieces_and_in_order()
    {
        var model = new ScriptedChatClient(Says("One ", "two ", "three."));
        var agent = HarnessAssistant.Create(model, _files);

        var pieces = await Send(agent, await agent.CreateSessionAsync(Ct), "Count");

        Assert.Equal(["One ", "two ", "three."], pieces);
    }

    [Fact]
    public async Task The_session_sends_the_earlier_turn_to_the_model()
    {
        var model = new ScriptedChatClient(Says("Hi ", "Alice."), Says("Alice."));
        var agent = HarnessAssistant.Create(model, _files);
        var session = await agent.CreateSessionAsync(Ct);

        await Send(agent, session, "My name is Alice.");
        await Send(agent, session, "What is my name?");

        var sent = model.Calls[1].Messages.Select(m => (m.Role, m.Text)).ToList();
        Assert.Contains((ChatRole.User, "My name is Alice."), sent);
        Assert.Contains((ChatRole.Assistant, "Hi Alice."), sent);
        Assert.Contains((ChatRole.User, "What is my name?"), sent);
    }

    [Fact]
    public async Task A_todo_added_in_one_turn_is_shown_to_the_model_in_the_next()
    {
        var model = new ScriptedChatClient(
            CallsTool("todos_add", "todos", new[] { new { title = "Book flights" } }),
            Says("Added."),
            Says("One item left."));
        var agent = HarnessAssistant.Create(model, _files);
        var session = await agent.CreateSessionAsync(Ct);

        await Send(agent, session, "Plan my trip.");
        await Send(agent, session, "What is left?");

        Assert.Contains(
            model.Calls[2].Messages,
            m => m.Text.Contains("Current todo list") && m.Text.Contains("Book flights"));
    }

    [Fact]
    public async Task A_memory_write_goes_to_the_supplied_file_store()
    {
        var model = new ScriptedChatClient(
            [new FunctionCallContent("call-1", "file_memory_write", new Dictionary<string, object?>
            {
                ["fileName"] = "plan.md",
                ["content"] = "Day 1: read the docs",
            })],
            Says("Saved."));
        var agent = HarnessAssistant.Create(model, _files);

        await Send(agent, await agent.CreateSessionAsync(Ct), "Save the plan.");

        // Each session gets its own folder in the store
        var folder = Assert.Single(await _files.ListChildrenAsync("", Ct));
        Assert.Equal(
            "Day 1: read the docs",
            await _files.ReadAsync($"{folder.Name}/plan.md", Ct));
    }
}
