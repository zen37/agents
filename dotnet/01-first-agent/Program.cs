using System;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using OpenAI.Chat;

// Load .env from the current directory or parent directories
DotNetEnv.Env.NoClobber().TraversePath().Load();

// Read Azure OpenAI configuration
var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT")
    ?? throw new InvalidOperationException("Set AZURE_OPENAI_ENDPOINT");

var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY")
    ?? throw new InvalidOperationException("Set AZURE_OPENAI_API_KEY");

var deploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT_NAME")
    ?? "gpt-4o-mini";

// Create Azure OpenAI client using API key
var client = new AzureOpenAIClient(
    new Uri(endpoint),
    new AzureKeyCredential(apiKey));

// Create agent
AIAgent agent = client
    .GetChatClient(deploymentName)
    .AsAIAgent(
        instructions: "You are a friendly assistant. Keep your answers brief.",
        name: "HelloAgent");

// Example 1: Non-streaming response
Console.WriteLine("=== Non-streaming ===");

Console.WriteLine(
    await agent.RunAsync("What is the largest city in France?"));

// Example 2: Streaming response
Console.WriteLine("\n=== Streaming ===");

await foreach (var update in agent.RunStreamingAsync(
    "Tell me a one-sentence fun fact."))
{
    Console.Write(update);
}

Console.WriteLine();