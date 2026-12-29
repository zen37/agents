using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

// Stands in for the model: streams the scripted replies in order and records each request.
// The sample only streams, so non-streaming calls aren't supported.
internal sealed class ScriptedChatClient(params AIContent[][] replies) : IChatClient
{
    private readonly Queue<AIContent[]> _replies = new(replies);

    public List<(List<ChatMessage> Messages, ChatOptions? Options)> Calls { get; } = [];

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Calls.Add((messages.ToList(), options));
        foreach (var content in _replies.Dequeue())
        {
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, [content]);
        }
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The sample only streams.");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
