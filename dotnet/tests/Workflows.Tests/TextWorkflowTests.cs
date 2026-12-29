using Microsoft.Agents.AI.Workflows;
using Xunit;

public class TextWorkflowTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<List<WorkflowEvent>> RunAsync(string input)
    {
        await using Run run = await InProcessExecution.RunAsync(
            TextWorkflow.Build(), input, cancellationToken: Ct);
        return run.NewEvents.ToList();
    }

    [Fact]
    public async Task Uppercase_runs_first_then_reverse_gets_its_result()
    {
        var events = await RunAsync("Hello, World!");

        Assert.Equal(
            [
                ("UppercaseExecutor", "HELLO, WORLD!"),
                ("ReverseTextExecutor", "!DLROW ,OLLEH"),
            ],
            events.OfType<ExecutorCompletedEvent>()
                .Select(e => (e.ExecutorId, e.Data?.ToString())));
    }

    [Fact]
    public async Task The_workflow_outputs_only_the_reversed_text()
    {
        var events = await RunAsync("abc");

        var output = Assert.Single(events.OfType<WorkflowOutputEvent>());
        Assert.Equal("CBA", output.Data);
    }
}
