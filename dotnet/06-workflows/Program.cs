// Teaching example: how to wire a workflow together.
//
// For this task alone, a workflow is unnecessary. This would be enough:
//     string.Concat("Hello, World!".ToUpperInvariant().Reverse())
// The steps are deliberately trivial so the focus stays on executors and edges.
//
// Workflows become useful when a process needs things such as:
//   - agents (LLM calls) as steps
//   - branching based on a step's result
//   - steps running in parallel
//   - pausing for human approval
//   - resuming a long run from a checkpoint
//   - events showing what each step did
// This example demonstrates only sequential steps and events.

using Microsoft.Agents.AI.Workflows;

// Build the workflow (see TextWorkflow.cs)
var workflow = TextWorkflow.Build();

// Run it
await using Run run = await InProcessExecution.RunAsync(workflow, "Hello, World!");

// Show what each step returned
foreach (WorkflowEvent evt in run.NewEvents)
{
    if (evt is ExecutorCompletedEvent executorComplete)
    {
        Console.WriteLine($"{executorComplete.ExecutorId}: {executorComplete.Data}");
    }
}
