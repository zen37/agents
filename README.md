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

## Testing

### Philosophy

- **Test your own code, not the model.** Real model calls are slow, cost money and word things differently each run.
- **Default tests run offline.** A fake `IChatClient` returns canned replies and records what it was sent.
- **Keep samples easy to read.** Only change a sample as much as testing it requires.

### How it's done here

So far `01-first-agent`, `02-agent-tools`, `03-conversations`, `04-memory`, `05-persistence`, `06-workflows`, `07-harness`, `08-no_harness` and `09-host` have tests. All follow the same pattern.

- `dotnet/01-first-agent/HelloAgent.cs` creates the agent from any `IChatClient`. `Program.cs` passes it the Azure client, and the tests pass it a fake one.
- `dotnet/tests/FirstAgent.Tests` compiles that file directly (a linked file, not a project reference).
- The tests check the agent's name, the instructions and question sent to the model, the reply, and the order of streamed pieces.
- `dotnet/02-agent-tools/WeatherAgent.cs` holds the weather tool and its agent, tested by `dotnet/tests/AgentTools.Tests`. The fake model asks for the tool, and the tests check that it runs and that its result goes back to the model.
- `dotnet/03-conversations/ConversationAgent.cs` is tested by `dotnet/tests/Conversations.Tests`, which checks that a session sends earlier turns (including streamed replies) and that a run without one doesn't.
- `dotnet/04-memory/VectorChatHistoryProvider.cs` is tested by `dotnet/tests/Memory.Tests`: the second turn receiving the first exchange, separate sessions, and resuming a saved session.
- `dotnet/05-persistence/FileChatHistoryProvider.cs` is tested by `dotnet/tests/Persistence.Tests`: history order, resuming from the saved file and separate sessions. Each test runs in its own temporary folder.
- `dotnet/06-workflows/TextWorkflow.cs` is tested by `dotnet/tests/Workflows.Tests`: the order of the steps, what each returns and the final output. No model is involved, so there is no fake client.
- `dotnet/07-harness/HarnessAssistant.cs` is tested by `dotnet/tests/Harness.Tests`: the tools offered to the model (no web search), streamed pieces, the session's earlier turn, the todo list carried into the next turn and where memory files are written. The tests keep those files in memory.
- `dotnet/08-no_harness` does the work of 07 without the harness package: `Assistant.cs` is the tool loop, next to the todo, mode and file memory tools. `dotnet/tests/NoHarness.Tests` checks the loop and those tools.
- `dotnet/09-host` is tested by `dotnet/tests/Host.Tests`, which starts the web app in memory with a fake model: the reply from `POST /chat`, what reaches the model, separate requests and a body that is not JSON.

#### Why each sample has an extra file

A test can't call code written as top-level statements in `Program.cs`, and that code connects to the real Azure client. So the part under test was moved into a class of its own:

| Sample | Extra file | What it holds |
|---|---|---|
| 01 | `HelloAgent.cs` | agent name and instructions |
| 02 | `WeatherAgent.cs` | agent and its weather tool |
| 03 | `ConversationAgent.cs` | agent name and instructions |
| 04 | `VectorChatHistoryProvider.cs` | chat history in a vector store |
| 05 | `FileChatHistoryProvider.cs` | chat history in a file |
| 06 | `TextWorkflow.cs` | workflow steps and wiring |
| 07 | `HarnessAssistant.cs` | harness agent and its options |
| 08 | `Assistant.cs`, `TodoList.cs`, `AgentMode.cs`, `FileMemory.cs` | tool loop and its tools |

09 has no extra file: a web app can be started by a test, which then swaps the registered `IChatClient` for a fake one.

This was a one-time change. The main flow is still in `Program.cs`: settings, the Azure client, the questions and the output. You can edit that without touching the tests. Edit the extra file to change what it holds, and update its tests if they check what you changed.

Run them from the repository root:

```bash
dotnet run --project dotnet/tests/FirstAgent.Tests
```

```bash
dotnet run --project dotnet/tests/AgentTools.Tests
```

```bash
dotnet run --project dotnet/tests/Conversations.Tests
```

```bash
dotnet run --project dotnet/tests/Memory.Tests
```

```bash
dotnet run --project dotnet/tests/Persistence.Tests
```

```bash
dotnet run --project dotnet/tests/Workflows.Tests
```

```bash
dotnet run --project dotnet/tests/Harness.Tests
```

```bash
dotnet run --project dotnet/tests/NoHarness.Tests
```

```bash
dotnet run --project dotnet/tests/Host.Tests
```

`dotnet test` would also need a `global.json` that opts in to Microsoft.Testing.Platform. This repo doesn't include one.

Only `Host.Tests` runs a `Program.cs`. The Azure connection and console output are not covered.

### In a production application

The idea is the same, with real projects instead of linked files:

```
src/MyApp.Agents/              agent definitions and tools (class library)
src/MyApp.Api/                 startup, configuration, model client wiring
tests/MyApp.Agents.Tests/      fake IChatClient, runs on every commit
tests/MyApp.IntegrationTests/  real model, runs less often
evals/MyApp.Evals/             scores answer quality
```

- **Wiring:** register the `IChatClient` with dependency injection and pass it to the agent, so tests can replace it.
- **Unit tests:** cover tools, history storage, permissions and error handling. Avoid asserting exact prompt text if prompts change often (the sample test here does, to show what reaches the model).
- **Integration tests:** make a few real calls and check what should always hold, such as which tool was called.
- **Evals:** rerun a fixed set of questions when the prompt or model changes and compare scores, for example with `Microsoft.Extensions.AI.Evaluation`.
- **CI:** build and run unit tests on every commit.
- **Operations:** prefer managed identity to API keys, and add tracing, timeouts and retry limits.
