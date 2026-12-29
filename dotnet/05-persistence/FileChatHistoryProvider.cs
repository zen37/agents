using System.Text.Json;
using Microsoft.Agents.AI;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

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
