using CommunityToolkit.VectorData.InMemory;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SampleApp;
using Xunit;

public class VectorChatHistoryProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryVectorStore _store = new();
    private readonly NumberedChatClient _model = new();

    private AIAgent CreateAgent() => _model.AsAIAgent(new ChatClientAgentOptions
    {
        ChatHistoryProvider = new VectorChatHistoryProvider(_store),
    });

    private static async Task Ask(AIAgent agent, AgentSession session, params string[] questions)
    {
        foreach (var question in questions)
            await agent.RunAsync(question, session, cancellationToken: Ct);
    }

    private IEnumerable<string> LastSent => _model.Calls[^1].Select(m => m.Text);

    [Fact]
    public async Task The_second_turn_sends_the_first_exchange()
    {
        var agent = CreateAgent();
        var session = await agent.CreateSessionAsync(Ct);

        await Ask(agent, session, "Q1", "Q2");

        Assert.Equal(["Q1", "A1", "Q2"], LastSent);
    }

    [Fact]
    public async Task Sessions_do_not_see_each_others_messages()
    {
        var agent = CreateAgent();
        var alice = await agent.CreateSessionAsync(Ct);
        var bob = await agent.CreateSessionAsync(Ct);

        await Ask(agent, alice, "Alice's question");
        await Ask(agent, bob, "Bob's question");

        Assert.Equal(["Bob's question"], LastSent);
    }

    [Fact]
    public async Task A_serialized_session_resumes_with_a_new_agent()
    {
        var agent = CreateAgent();
        var session = await agent.CreateSessionAsync(Ct);
        await Ask(agent, session, "Q1");

        var saved = await agent.SerializeSessionAsync(session, cancellationToken: Ct);
        var newAgent = CreateAgent();
        var resumed = await newAgent.DeserializeSessionAsync(saved, cancellationToken: Ct);
        await Ask(newAgent, resumed, "Q2");

        Assert.Equal(["Q1", "A1", "Q2"], LastSent);
    }
}
