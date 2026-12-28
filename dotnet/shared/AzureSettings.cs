using System;

public record AzureSettings(string Endpoint, string ApiKey, string DeploymentName)
{
    public static AzureSettings Load()
    {
        DotNetEnv.Env.NoClobber().TraversePath().Load();

        return new AzureSettings(
            Required("AZURE_OPENAI_ENDPOINT"),
            Required("AZURE_OPENAI_API_KEY"),
            Required("AZURE_OPENAI_DEPLOYMENT_NAME"));
    }

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException($"Set {name}");

    // A record's default ToString() prints every property, including ApiKey.
    // Override it so the key doesn't leak if this object is printed or logged.
    public override string ToString() => $"AzureSettings({Endpoint}, {DeploymentName})";
}

/*

public sealed class AzureSettings
{
    public string Endpoint { get; }
    public string ApiKey { get; }
    public string DeploymentName { get; }

    public AzureSettings(string endpoint, string apiKey, string deploymentName)
    {
        Endpoint = endpoint;
        ApiKey = apiKey;
        DeploymentName = deploymentName;
    }

    public static AzureSettings Load()
    {
        DotNetEnv.Env.NoClobber().TraversePath().Load();

        return new AzureSettings(
            Required("AZURE_OPENAI_ENDPOINT"),
            Required("AZURE_OPENAI_API_KEY"),
            Required("AZURE_OPENAI_DEPLOYMENT_NAME"));
    }

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException($"Set {name}");
}

*/