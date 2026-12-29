using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;

var settings = AzureSettings.Load();

// Create Azure OpenAI client using API key
IChatClient chatClient = new AzureOpenAIClient(
        new Uri(settings.Endpoint),
        new AzureKeyCredential(settings.ApiKey))
    .GetChatClient(settings.DeploymentName)
    .AsIChatClient();

// Holds the history, todos, mode and notes across turns (see Assistant.cs)
var assistant = new Assistant(chatClient, FileMemory.NewSessionFolder());

Console.WriteLine("Agent ready. Type 'exit' to quit.");
while (true)
{
    Console.Write("> ");
    string? input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    await foreach (string text in assistant.SendAsync(input))
    {
        Console.Write(text);
    }

    Console.WriteLine();
}
