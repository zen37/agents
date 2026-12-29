using Microsoft.Agents.AI.Workflows;

// The workflow's steps and wiring, in one place so tests can build it
public static class TextWorkflow
{
    public static Workflow Build()
    {
        // Step 1: convert text to uppercase (a function turned into an executor)
        Func<string, string> uppercaseFunc = s => s.ToUpperInvariant();
        var uppercase = uppercaseFunc.BindAsExecutor("UppercaseExecutor");

        // Step 2: reverse the text (a class-based executor)
        ReverseTextExecutor reverse = new();

        // Connect the steps: uppercase -> reverse
        // The edge passes the output of one step to the next as its input
        WorkflowBuilder builder = new(uppercase);
        builder.AddEdge(uppercase, reverse).WithOutputFrom(reverse);
        var workflow = builder.Build();

        return workflow;
    }
}

public class ReverseTextExecutor() : Executor<string, string>("ReverseTextExecutor")
{
    public override ValueTask<string> HandleAsync(
        string message, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(string.Concat(message.Reverse()));
    }
}
