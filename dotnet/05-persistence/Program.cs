using System.Text.Json;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using SampleApp;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

const string SessionFile = "session.json";

var settings = AzureSettings.Load();

var client = new AzureOpenAIClient(
    new Uri(settings.Endpoint),
    new AzureKeyCredential(settings.ApiKey));

AIAgent agent = client
    .GetChatClient(settings.DeploymentName)
    .AsAIAgent(new ChatClientAgentOptions
    {
        Name = "MemoryAgent",
        ChatOptions = new() { Instructions = "You are a friendly assistant. Keep your answers brief." },
        ChatHistoryProvider = new FileChatHistoryProvider(),
    });

// Resume the saved session if there is one, otherwise start a new one
AgentSession session = File.Exists(SessionFile)
    ? await agent.DeserializeSessionAsync(
        JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(SessionFile)))
    : await agent.CreateSessionAsync();

var question = args.Length > 0 ? string.Join(' ', args) : "What do you know about me?";
Console.WriteLine(await agent.RunAsync(question, session));

// Save the session for the next run
JsonElement serialized = await agent.SerializeSessionAsync(session);
await File.WriteAllTextAsync(SessionFile, serialized.GetRawText());

namespace SampleApp
{
    internal sealed class FileChatHistoryProvider : ChatHistoryProvider
    {
        private readonly ProviderSessionState<State> _sessionState = new(
            _ => new State(Guid.NewGuid().ToString("N")),
            nameof(FileChatHistoryProvider));

        public override IReadOnlyList<string> StateKeys => [_sessionState.StateKey];

        private string PathFor(AgentSession? session) =>
            $"history-{_sessionState.GetOrInitializeState(session).SessionDbKey}.json";

        private static async Task<List<ChatMessage>> ReadAsync(string path, CancellationToken ct) =>
            File.Exists(path)
                ? JsonSerializer.Deserialize<List<ChatMessage>>(await File.ReadAllTextAsync(path, ct))!
                : [];

        // Before each run: load the earlier messages
        protected override async ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(
            InvokingContext context, CancellationToken cancellationToken = default)
        {
            var path = PathFor(context.Session);
            var messages = await ReadAsync(path, cancellationToken);

            Console.WriteLine($"[loaded {messages.Count} messages from {path}]");
            foreach (var message in messages)
                Console.WriteLine($"  {message.Role}: {message.Text}");

            return messages;
        }

        // After each run: append the new messages
        protected override async ValueTask StoreChatHistoryAsync(
            InvokedContext context, CancellationToken cancellationToken = default)
        {
            var path = PathFor(context.Session);
            var messages = await ReadAsync(path, cancellationToken);
            messages.AddRange(context.RequestMessages);
            messages.AddRange(context.ResponseMessages ?? []);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(messages), cancellationToken);
        }

        public sealed class State(string sessionDbKey)
        {
            public string SessionDbKey { get; } = sessionDbKey;
        }
    }
}