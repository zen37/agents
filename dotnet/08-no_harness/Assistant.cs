using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

// What a harness does, written by hand: call the model, run the tools it asks for,
// send the results back, and repeat until it answers without asking for a tool.
public sealed class Assistant
{
    // Stops a model that keeps asking for tools
    private const int MaxModelCalls = 40;

    private readonly IChatClient _client;
    private readonly TodoList _todos = new();
    private readonly AgentMode _mode = new();
    private readonly FileMemory _memory;
    private readonly Dictionary<string, AIFunction> _tools;

    // The whole conversation. The model remembers nothing, so it is sent on every call.
    private readonly List<ChatMessage> _history = [];

    public Assistant(IChatClient client, string memoryFolder)
    {
        _client = client;
        _memory = new FileMemory(memoryFolder);
        _tools = _todos.Tools()
            .Concat(_mode.Tools())
            .Concat(_memory.Tools())
            .ToDictionary(tool => tool.Name);
    }

    // Runs one turn and returns the reply text in pieces, as it arrives
    public async IAsyncEnumerable<string> SendAsync(
        string input, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _history.Add(new ChatMessage(ChatRole.User, input));

        for (int call = 0; call < MaxModelCalls; call++)
        {
            var options = new ChatOptions
            {
                Instructions = Instructions(),
                Tools = [.. _tools.Values],
            };

            // The current todos and notes are added to this request only, not to the history
            List<ChatMessage> request = [.. _history, new(ChatRole.User, State())];

            List<ChatResponseUpdate> updates = [];
            await foreach (var update in _client.GetStreamingResponseAsync(request, options, cancellationToken))
            {
                updates.Add(update);
                if (update.Text.Length > 0)
                {
                    yield return update.Text;
                }
            }

            var response = updates.ToChatResponse();
            _history.AddRange(response.Messages);

            var toolCalls = response.Messages
                .SelectMany(message => message.Contents)
                .OfType<FunctionCallContent>()
                .ToList();

            if (toolCalls.Count == 0)
            {
                yield break; // the model is done
            }

            List<AIContent> results = [];
            foreach (var toolCall in toolCalls)
            {
                results.Add(new FunctionResultContent(toolCall.CallId, await RunTool(toolCall, cancellationToken)));
            }

            _history.Add(new ChatMessage(ChatRole.Tool, results));
        }

        yield return "(Stopped: too many tool calls in one turn.)";
    }

    // A failure goes back to the model as text, so it can try something else
    private async Task<object?> RunTool(FunctionCallContent call, CancellationToken cancellationToken)
    {
        if (!_tools.TryGetValue(call.Name, out var tool))
        {
            return $"Error: there is no tool named {call.Name}.";
        }

        try
        {
            return await tool.InvokeAsync(new AIFunctionArguments(call.Arguments), cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            return $"Error: {error.Message}";
        }
    }

    private string Instructions() => $"""
        You are a helpful AI assistant that uses tools to complete tasks.
        Think before acting, say what you are doing between tool calls, and finish with a short summary.

        Todos: for a task with several steps, add them with todos_add and mark each one
        done with todos_complete. Don't add todos for simple requests.

        Memory: the file_memory_* tools keep notes. Save plans and results you will need later.

        Modes: you are in {_mode.Current} mode.
        - plan: add todos, ask clarifying questions one at a time, save the plan to memory
          and ask for approval. After approval, switch to execute with mode_set.
        - execute: work through the todos without asking questions.
        Only switch modes when the user allows it.
        """;

    private string State() => $"""
        ### Current todo list
        {_todos.Describe()}

        ### Saved notes
        {_memory.Index()}
        """;
}
