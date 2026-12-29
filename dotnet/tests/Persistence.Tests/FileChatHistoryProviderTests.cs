using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SampleApp;
using Xunit;

public sealed class FileChatHistoryProviderTests : IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeChatClient _model = new("OK.");
    private readonly string _previousDirectory = Directory.GetCurrentDirectory();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("history-tests-");

    // The provider writes to the current directory, so each test gets an empty one
    public FileChatHistoryProviderTests() => Directory.SetCurrentDirectory(_folder.FullName);

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_previousDirectory);
        _folder.Delete(recursive: true);
    }

    private AIAgent CreateAgent() => _model.AsAIAgent(new ChatClientAgentOptions
    {
        ChatHistoryProvider = new FileChatHistoryProvider(),
    });

    private IEnumerable<string> LastSent => _model.Calls[^1].Messages.Select(m => m.Text);

    [Fact]
    public async Task A_new_session_starts_with_no_history()
    {
        var agent = CreateAgent();
        var session = await agent.CreateSessionAsync(Ct);

        await agent.RunAsync("Q1", session, cancellationToken: Ct);

        Assert.Equal(["Q1"], LastSent);
    }

    [Fact]
    public async Task Every_earlier_turn_is_sent_in_order_without_duplicates()
    {
        var agent = CreateAgent();
        var session = await agent.CreateSessionAsync(Ct);

        foreach (var question in new[] { "Q1", "Q2", "Q3" })
            await agent.RunAsync(question, session, cancellationToken: Ct);

        Assert.Equal(["Q1", "OK.", "Q2", "OK.", "Q3"], LastSent);
    }

    // What happens between two runs of the sample
    [Fact]
    public async Task A_saved_session_resumes_with_a_new_agent()
    {
        var agent = CreateAgent();
        var session = await agent.CreateSessionAsync(Ct);
        await agent.RunAsync("Q1", session, cancellationToken: Ct);
        var saved = await agent.SerializeSessionAsync(session, cancellationToken: Ct);

        var newAgent = CreateAgent();
        var resumed = await newAgent.DeserializeSessionAsync(saved, cancellationToken: Ct);
        await newAgent.RunAsync("Q2", resumed, cancellationToken: Ct);

        Assert.Equal(["Q1", "OK.", "Q2"], LastSent);
        Assert.Single(_folder.GetFiles("history-*.json"));
    }

    [Fact]
    public async Task Sessions_do_not_see_each_others_messages()
    {
        var agent = CreateAgent();
        var alice = await agent.CreateSessionAsync(Ct);
        var bob = await agent.CreateSessionAsync(Ct);

        await agent.RunAsync("Alice's question", alice, cancellationToken: Ct);
        await agent.RunAsync("Bob's question", bob, cancellationToken: Ct);

        Assert.Equal(["Bob's question"], LastSent);
    }
}
