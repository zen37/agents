using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Xunit;

public class ChatEndpointTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Program.cs reads these at startup. Values already set win over .env,
    // so the tests never pick up the real key.
    static ChatEndpointTests()
    {
        Environment.SetEnvironmentVariable("AZURE_OPENAI_ENDPOINT", "https://example.invalid/");
        Environment.SetEnvironmentVariable("AZURE_OPENAI_API_KEY", "test-key");
        Environment.SetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME", "test-deployment");
    }

    // Starts the app in memory, with the fake model in place of Azure OpenAI
    private static WebApplicationFactory<Program> App(IChatClient model) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.ClearProviders()); // quiet test output
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IChatClient>();
                services.AddSingleton(model);
            });
        });

    private sealed record ChatReply(string Reply);

    [Fact]
    public async Task Chat_returns_the_reply()
    {
        await using var app = App(new FakeChatClient("Hello ", "there."));

        var response = await app.CreateClient()
            .PostAsJsonAsync("/chat", new { message = "Hi" }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ChatReply>(Ct);
        Assert.Equal("Hello there.", body!.Reply);
    }

    [Fact]
    public async Task The_model_receives_the_instructions_and_the_message()
    {
        var model = new FakeChatClient("Ok.");
        await using var app = App(model);

        await app.CreateClient().PostAsJsonAsync("/chat", new { message = "Hi" }, Ct);

        var call = Assert.Single(model.Calls);
        Assert.Equal(
            "You are a friendly assistant. Keep your answers brief.",
            call.Options!.Instructions);
        var message = Assert.Single(call.Messages);
        Assert.Equal((ChatRole.User, "Hi"), (message.Role, message.Text));
    }

    [Fact]
    public async Task Each_request_starts_a_new_conversation()
    {
        var model = new FakeChatClient("Ok.");
        await using var app = App(model);
        var client = app.CreateClient();

        await client.PostAsJsonAsync("/chat", new { message = "My name is Alice." }, Ct);
        await client.PostAsJsonAsync("/chat", new { message = "What is my name?" }, Ct);

        Assert.Equal("What is my name?", Assert.Single(model.Calls[1].Messages).Text);
    }

    [Fact]
    public async Task A_body_that_is_not_json_is_rejected_without_calling_the_model()
    {
        var model = new FakeChatClient("Ok.");
        await using var app = App(model);

        var response = await app.CreateClient().PostAsync(
            "/chat", new StringContent("not json", Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(model.Calls);
    }
}
