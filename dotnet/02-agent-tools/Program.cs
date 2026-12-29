using System;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

var settings = AzureSettings.Load();

// Create agent with its weather tool (see WeatherAgent.cs)
AIAgent agent = WeatherAgent.Create(
    new AzureOpenAIClient(new Uri(settings.Endpoint), new AzureKeyCredential(settings.ApiKey))
        .GetChatClient(settings.DeploymentName)
        .AsIChatClient());

Console.WriteLine(await agent.RunAsync("What is the weather like in Amsterdam?"));