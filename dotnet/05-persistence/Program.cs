using System.Text.Json;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using SampleApp;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

const string SessionFile = "session.json";

var settings = AzureSettings.Load();

var client = new AzureOpenAIClient(
    new Uri(settings.Endpoint),
    new AzureKeyCredential(settings.ApiKey));

AIAgent agent = client
    .GetChatClient(settings.DeploymentName)
    .AsAIAgent(new ChatClientAgentOptions
    {
        Name = "MemoryAgent",
        ChatOptions = new() { Instructions = "You are a friendly assistant. Keep your answers brief." },
        ChatHistoryProvider = new FileChatHistoryProvider(),
    });

// Resume the saved session if there is one, otherwise start a new one
AgentSession session = File.Exists(SessionFile)
    ? await agent.DeserializeSessionAsync(
        JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(SessionFile)))
    : await agent.CreateSessionAsync();

var question = args.Length > 0 ? string.Join(' ', args) : "What do you know about me?";
Console.WriteLine(await agent.RunAsync(question, session));

// Save the session for the next run
JsonElement serialized = await agent.SerializeSessionAsync(session);
await File.WriteAllTextAsync(SessionFile, serialized.GetRawText());
