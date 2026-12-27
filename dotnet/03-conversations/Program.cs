using System;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using OpenAI.Chat;

DotNetEnv.Env.NoClobber().TraversePath().Load();

var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")
    ?? throw new InvalidOperationException("Set AZURE_OPENAI_ENDPOINT");
var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Set AZURE_OPENAI_API_KEY");
var deploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME")
    ?? "gpt-4o-mini";

AIAgent agent = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey))
    .GetChatClient(deploymentName)
    .AsAIAgent(
        instructions: "You are a friendly assistant. Keep your answers brief.",
        name: "ConversationAgent");

// The session holds the conversation history
AgentSession session = await agent.CreateSessionAsync();

// Non-streaming: waits for the whole answer, then prints it once
Console.WriteLine("=== Turn 1, non-streaming ===");
Console.WriteLine(await agent.RunAsync("My name is Alice and I love hiking.", session));

// Streaming: prints each piece as soon as it arrives
Console.WriteLine("\n=== Turn 2, streaming ===");
await foreach (var update in agent.RunStreamingAsync(
    "Suggest three hikes for me and describe each one.", session))
{
    Console.Write(update);   // Write, not WriteLine: pieces join into one text
}
Console.WriteLine();         // end the line after the last piece

// Same session, so the agent still has both earlier turns
Console.WriteLine("\n=== Turn 3, non-streaming ===");
Console.WriteLine(await agent.RunAsync("What do you remember about me?", session));


Console.WriteLine("\n=== Without the session ===");
Console.WriteLine(await agent.RunAsync("What do you remember about me?"));