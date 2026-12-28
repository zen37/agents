using Microsoft.Extensions.AI;
using Xunit;

public class HelloAgentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Agent_is_named_HelloAgent()
    {
        var agent = HelloAgent.Create(new FakeChatClient());

        Assert.Equal("HelloAgent", agent.Name);
    }

    [Fact]
    public async Task RunAsync_sends_the_instructions_and_question_to_the_model()
    {
        var model = new FakeChatClient("Paris.");

        await HelloAgent.Create(model).RunAsync("Largest city in France?", cancellationToken: Ct);

        var call = Assert.Single(model.Calls);
        Assert.Equal(
            "You are a friendly assistant. Keep your answers brief.",
            call.Options?.Instructions);
        var message = Assert.Single(call.Messages);
        Assert.Equal(ChatRole.User, message.Role);
        Assert.Equal("Largest city in France?", message.Text);
    }

    [Fact]
    public async Task RunAsync_returns_the_model_reply()
    {
        var agent = HelloAgent.Create(new FakeChatClient("Paris."));

        var response = await agent.RunAsync("Largest city in France?", cancellationToken: Ct);

        Assert.Equal("Paris.", response.Text);
    }

    [Fact]
    public async Task RunStreamingAsync_yields_the_pieces_in_order()
    {
        var agent = HelloAgent.Create(new FakeChatClient("Honey ", "never ", "spoils."));

        var pieces = new List<string>();
        await foreach (var update in agent.RunStreamingAsync("Fun fact?", cancellationToken: Ct))
            pieces.Add(update.Text);

        Assert.Equal(["Honey ", "never ", "spoils."], pieces);
    }
}
