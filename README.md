## Get started with Agent Framework

https://learn.microsoft.com/en-us/agent-framework/get-started/

## Async and streaming

Calls to an `AIAgent` are asynchronous. Always `await` them, and avoid blocking with `.Result` or `.GetAwaiter().GetResult()`.

The choice is between a complete response and a streamed one. Both are async.

| | `RunAsync` | `RunStreamingAsync` |
|---|---|---|
| Returns | The whole response at once | Pieces as they are generated |
| Total time | About the same | About the same |
| Feels | Slower for long answers | Faster, text appears early |
| Code | Simpler | Needs `await foreach` |

**Use `RunAsync` (default)** when:
- code consumes the result (JSON parsing, saving, pipelines)
- the response must be checked before anyone sees it
- it's a background job or one agent calling another

**Use `RunStreamingAsync`** when:
- a person is watching, as in a chat UI or console
- answers are long

Streaming can fail halfway, leaving a partial answer that your code has to handle.
