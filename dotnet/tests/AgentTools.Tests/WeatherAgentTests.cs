using Microsoft.Extensions.AI;
using Xunit;

public class WeatherAgentTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ChatMessage Says(string text) => new(ChatRole.Assistant, text);

    private static ChatMessage AsksForWeather(string location) => new(ChatRole.Assistant,
    [
        new FunctionCallContent("call-1", "GetWeather",
            new Dictionary<string, object?> { ["location"] = location }),
    ]);

    [Fact]
    public void GetWeather_reports_the_requested_location()
    {
        Assert.Equal(
            "The weather in Oslo is cloudy with a high of 15°C.",
            WeatherAgent.GetWeather("Oslo"));
    }

    [Fact]
    public async Task The_model_is_offered_the_weather_tool_with_its_descriptions()
    {
        var model = new ScriptedChatClient(Says("Hello."));

        await WeatherAgent.Create(model).RunAsync("Hi", cancellationToken: Ct);

        var options = Assert.Single(model.Calls).Options;
        var tool = Assert.IsAssignableFrom<AIFunction>(Assert.Single(options!.Tools!));
        Assert.Equal("GetWeather", tool.Name);
        Assert.Equal("Get the weather for a given location.", tool.Description);
        var location = tool.JsonSchema.GetProperty("properties").GetProperty("location");
        Assert.Equal(
            "The location to get the weather for.",
            location.GetProperty("description").GetString());
    }

    [Fact]
    public async Task A_tool_request_runs_the_tool_and_sends_the_result_back()
    {
        var model = new ScriptedChatClient(
            AsksForWeather("Amsterdam"), Says("Cloudy, 15°C."));

        var response = await WeatherAgent.Create(model)
            .RunAsync("Weather in Amsterdam?", cancellationToken: Ct);

        Assert.Equal(2, model.Calls.Count);
        var result = Assert.Single(
            model.Calls[1].Messages.SelectMany(m => m.Contents).OfType<FunctionResultContent>());
        Assert.Equal("call-1", result.CallId);
        Assert.Equal(
            "The weather in Amsterdam is cloudy with a high of 15°C.",
            result.Result?.ToString());
        Assert.Equal("Cloudy, 15°C.", response.Text);
    }
}
