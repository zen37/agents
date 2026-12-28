using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

// Takes any IChatClient, so tests can pass a fake one instead of Azure OpenAI
public static class HelloAgent
{
    public static AIAgent Create(IChatClient client) =>
        client.AsAIAgent(
            instructions: "You are a friendly assistant. Keep your answers brief.",
            name: "HelloAgent");
}
