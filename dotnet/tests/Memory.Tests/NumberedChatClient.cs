using Microsoft.Extensions.AI;

// Fake model that replies "A1", "A2", ... Like a real service, it gives each reply its own MessageId
internal sealed class NumberedChatClient : IChatClient
{
    public List<List<ChatMessage>> Calls { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Calls.Add(messages.ToList());
        var reply = new ChatMessage(ChatRole.Assistant, $"A{Calls.Count}")
        {
            MessageId = Guid.NewGuid().ToString("N"),
        };
        return Task.FromResult(new ChatResponse(reply));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The sample doesn't stream.");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
