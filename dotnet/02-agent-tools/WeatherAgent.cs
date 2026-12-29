using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

// Takes any IChatClient, so tests can pass a fake one instead of Azure OpenAI
public static class WeatherAgent
{
    [Description("Get the weather for a given location.")]
    public static string GetWeather(
        [Description("The location to get the weather for.")] string location)
    {
        Console.WriteLine($"[tool called: GetWeather({location})]");
        return $"The weather in {location} is cloudy with a high of 15°C.";
    }

    public static AIAgent Create(IChatClient client) =>
        client.AsAIAgent(
            instructions: "You are a helpful assistant.",
            tools: [AIFunctionFactory.Create(GetWeather)]);
}
