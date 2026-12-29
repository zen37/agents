using Microsoft.Extensions.AI;
using Xunit;

public sealed class AssistantTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Each test writes its notes to its own temporary folder
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static AIContent[] Says(params string[] pieces) =>
        [.. pieces.Select(piece => new TextContent(piece))];

    private static AIContent[] CallsTool(string name, params (string Name, object Value)[] arguments) =>
        [new FunctionCallContent("call-1", name,
            arguments.ToDictionary(a => a.Name, a => (object?)a.Value))];

    private static async Task<List<string>> Send(Assistant assistant, string input)
    {
        List<string> pieces = [];
        await foreach (var piece in assistant.SendAsync(input, Ct))
        {
            pieces.Add(piece);
        }

        return pieces;
    }

    private static string ToolResult(ScriptedChatClient model, int call) =>
        model.Calls[call].Messages
            .SelectMany(m => m.Contents).OfType<FunctionResultContent>()
            .Last().Result!.ToString()!;

    [Fact]
    public async Task The_reply_arrives_in_pieces_and_in_order()
    {
        var model = new ScriptedChatClient(Says("One ", "two ", "three."));

        var pieces = await Send(new Assistant(model, _folder), "Count");

        Assert.Equal(["One ", "two ", "three."], pieces);
    }

    [Fact]
    public async Task The_next_turn_sends_the_earlier_one()
    {
        var model = new ScriptedChatClient(Says("Hi ", "Alice."), Says("Alice."));
        var assistant = new Assistant(model, _folder);

        await Send(assistant, "My name is Alice.");
        await Send(assistant, "What is my name?");

        var sent = model.Calls[1].Messages.Select(m => (m.Role, m.Text)).ToList();
        Assert.Contains((ChatRole.User, "My name is Alice."), sent);
        Assert.Contains((ChatRole.Assistant, "Hi Alice."), sent);
        Assert.Contains((ChatRole.User, "What is my name?"), sent);
    }

    [Fact]
    public async Task A_todo_is_added_and_shown_to_the_model()
    {
        var model = new ScriptedChatClient(
            CallsTool("todos_add", ("todos", new[] { new { title = "Book flights" } })),
            Says("Added."));

        await Send(new Assistant(model, _folder), "Plan my trip.");

        Assert.Contains("- 1 [open] Book flights", model.Calls[1].Messages[^1].Text);
    }

    [Fact]
    public async Task Switching_mode_changes_the_instructions()
    {
        var model = new ScriptedChatClient(
            CallsTool("mode_set", ("mode", "execute")), Says("Going."));

        await Send(new Assistant(model, _folder), "Go ahead.");

        Assert.Contains("in plan mode", model.Calls[0].Options!.Instructions);
        Assert.Contains("in execute mode", model.Calls[1].Options!.Instructions);
    }

    [Fact]
    public async Task A_memory_write_creates_the_file()
    {
        var model = new ScriptedChatClient(
            CallsTool("file_memory_write", ("fileName", "plan.md"), ("content", "Day 1")),
            Says("Saved."));

        await Send(new Assistant(model, _folder), "Save the plan.");

        Assert.Equal("Day 1", File.ReadAllText(Path.Combine(_folder, "plan.md")));
    }

    [Fact]
    public async Task A_file_name_cannot_lead_outside_the_folder()
    {
        var name = $"{Guid.NewGuid()}.md";
        var model = new ScriptedChatClient(
            CallsTool("file_memory_write", ("fileName", $"../{name}"), ("content", "x")),
            Says("No."));

        await Send(new Assistant(model, _folder), "Save it.");

        Assert.StartsWith("Error:", ToolResult(model, 1));
        Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), name)));
    }

    [Fact]
    public async Task An_unknown_tool_is_reported_to_the_model()
    {
        var model = new ScriptedChatClient(CallsTool("web_search"), Says("I can't."));

        await Send(new Assistant(model, _folder), "Search.");

        Assert.Equal("Error: there is no tool named web_search.", ToolResult(model, 1));
    }

    [Fact]
    public async Task A_model_that_keeps_calling_tools_is_stopped()
    {
        var model = new ScriptedChatClient(
            [.. Enumerable.Range(0, 40).Select(_ => CallsTool("mode_get"))]);

        var pieces = await Send(new Assistant(model, _folder), "Loop.");

        Assert.Equal(40, model.Calls.Count);
        Assert.Equal("(Stopped: too many tool calls in one turn.)", Assert.Single(pieces));
    }
}
