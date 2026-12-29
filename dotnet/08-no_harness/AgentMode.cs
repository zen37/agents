using System.ComponentModel;
using Microsoft.Extensions.AI;

public sealed class AgentMode
{
    public string Current { get; private set; } = "plan";

    public IEnumerable<AIFunction> Tools() =>
    [
        AIFunctionFactory.Create(Get, "mode_get"),
        AIFunctionFactory.Create(Set, "mode_set"),
    ];

    [Description("Get the current mode.")]
    private string Get() => Current;

    [Description("Switch mode. The mode is 'plan' or 'execute'.")]
    private string Set(string mode)
    {
        if (mode is not ("plan" or "execute"))
        {
            return "Error: the mode must be 'plan' or 'execute'.";
        }

        Current = mode;
        return $"Mode is now {mode}.";
    }
}
