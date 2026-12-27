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

Console.WriteLine("=== Turn 1 using session ===");
Console.WriteLine(await agent.RunAsync("My name is Alice and I love hiking.", session));

Console.WriteLine("\n=== Turn 2, using session ===");
Console.WriteLine(await agent.RunAsync("What do you remember about me?", session));

Console.WriteLine("\n=== Without the session ===");
Console.WriteLine(await agent.RunAsync("What do you remember about me?"));