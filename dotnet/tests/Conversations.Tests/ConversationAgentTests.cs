using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Xunit;

public class ConversationAgentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static IEnumerable<(ChatRole, string)> Sent(FakeChatClient model, int call) =>
        model.Calls[call].Messages.Select(m => (m.Role, m.Text));

    [Fact]
    public async Task The_same_session_sends_the_earlier_turns()
    {
        var model = new FakeChatClient("OK.");
        var agent = ConversationAgent.Create(model);
        AgentSession session = await agent.CreateSessionAsync(Ct);

        await agent.RunAsync("My name is Alice.", session, cancellationToken: Ct);
        await agent.RunAsync("What is my name?", session, cancellationToken: Ct);

        Assert.Equal(
            [
                (ChatRole.User, "My name is Alice."),
                (ChatRole.Assistant, "OK."),
                (ChatRole.User, "What is my name?"),
            ],
            Sent(model, 1));
    }

    [Fact]
    public async Task A_streamed_reply_is_kept_in_the_session_as_one_message()
    {
        var model = new FakeChatClient("Try ", "the ", "coast.");
        var agent = ConversationAgent.Create(model);
        AgentSession session = await agent.CreateSessionAsync(Ct);

        await foreach (var _ in agent.RunStreamingAsync("Suggest a hike.", session, cancellationToken: Ct))
        {
        }
        await agent.RunAsync("Another?", session, cancellationToken: Ct);

        Assert.Equal(
            [
                (ChatRole.User, "Suggest a hike."),
                (ChatRole.Assistant, "Try the coast."),
                (ChatRole.User, "Another?"),
            ],
            Sent(model, 1));
    }

    [Fact]
    public async Task Without_the_session_earlier_turns_are_not_sent()
    {
        var model = new FakeChatClient("OK.");
        var agent = ConversationAgent.Create(model);
        AgentSession session = await agent.CreateSessionAsync(Ct);

        await agent.RunAsync("My name is Alice.", session, cancellationToken: Ct);
        await agent.RunAsync("What is my name?", cancellationToken: Ct);

        Assert.Equal([(ChatRole.User, "What is my name?")], Sent(model, 1));
    }
}
