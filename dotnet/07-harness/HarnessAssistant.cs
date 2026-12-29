using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

#pragma warning disable MAAI001 // the harness file store types are experimental

// Takes any IChatClient, so tests can pass a fake one instead of Azure OpenAI
public static class HarnessAssistant
{
    // fileMemory: where the agent keeps its notes. When null, the harness writes
    // them under ./agent-file-memory.
    public static AIAgent Create(IChatClient client, AgentFileStore? fileMemory = null) =>
        client.AsHarnessAgent(new HarnessAgentOptions
        {
            // Hosted web search is on by default; Azure OpenAI chat completions doesn't support it.
            DisableWebSearch = true,
            FileMemoryStore = fileMemory,
        });
}

#pragma warning restore MAAI001
