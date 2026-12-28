using System;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;


var settings = AzureSettings.Load();

// Create Azure OpenAI client using API key
var client = new AzureOpenAIClient(
    new Uri(settings.Endpoint),
    new AzureKeyCredential(settings.ApiKey));

// Create agent (see HelloAgent.cs)
AIAgent agent = HelloAgent.Create(
    client.GetChatClient(settings.DeploymentName).AsIChatClient());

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