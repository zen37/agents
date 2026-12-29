using System;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

var settings = AzureSettings.Load();

// Create agent (see ConversationAgent.cs)
AIAgent agent = ConversationAgent.Create(
    new AzureOpenAIClient(new Uri(settings.Endpoint), new AzureKeyCredential(settings.ApiKey))
        .GetChatClient(settings.DeploymentName)
        .AsIChatClient());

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