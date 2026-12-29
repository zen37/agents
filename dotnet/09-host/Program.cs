using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

var settings = AzureSettings.Load();
var builder = WebApplication.CreateBuilder(args);

// The model connection, shared through dependency injection
builder.Services.AddSingleton<IChatClient>(
    new AzureOpenAIClient(new Uri(settings.Endpoint), new AzureKeyCredential(settings.ApiKey))
        .GetChatClient(settings.DeploymentName)
        .AsIChatClient());

// Register a named agent
builder.Services.AddKeyedSingleton<AIAgent>("assistant", (sp, _) =>
    new ChatClientAgent(
        sp.GetRequiredService<IChatClient>(),
        instructions: "You are a friendly assistant. Keep your answers brief.",
        name: "assistant"));

var app = builder.Build();

// POST /chat {"message": "..."}
app.MapPost("/chat", async (
    ChatRequest request,
    [FromKeyedServices("assistant")] AIAgent agent,
    CancellationToken cancellationToken) =>
{
    var response = await agent.RunAsync(request.Message, cancellationToken: cancellationToken);
    return Results.Ok(new { reply = response.Text });
});

app.Run();

record ChatRequest(string Message);