using System.ComponentModel;
using Microsoft.Extensions.AI;

public record NewTodo(string Title, string? Description = null);

public record Todo(int Id, string Title, string? Description, bool Done = false, string? Reason = null);

public record Completion(int Id, string? Reason = null);

public sealed class TodoList
{
    private readonly List<Todo> _todos = [];
    private int _lastId;

    public IEnumerable<AIFunction> Tools() =>
    [
        AIFunctionFactory.Create(Add, "todos_add"),
        AIFunctionFactory.Create(Complete, "todos_complete"),
        AIFunctionFactory.Create(Remove, "todos_remove"),
        AIFunctionFactory.Create(GetRemaining, "todos_get_remaining"),
        AIFunctionFactory.Create(GetAll, "todos_get_all"),
    ];

    public string Describe() => _todos.Count == 0
        ? "- none yet"
        : string.Join("\n", _todos.Select(t => $"- {t.Id} [{(t.Done ? "done" : "open")}] {t.Title}"));

    [Description("Add one or more todo items.")]
    private List<Todo> Add(NewTodo[] todos)
    {
        var added = todos.Select(t => new Todo(++_lastId, t.Title, t.Description)).ToList();
        _todos.AddRange(added);
        return added;
    }

    [Description("Mark todo items as done. Say how each one was completed.")]
    private string Complete(Completion[] items)
    {
        int count = 0;
        foreach (var item in items)
        {
            int index = _todos.FindIndex(t => t.Id == item.Id);
            if (index >= 0)
            {
                _todos[index] = _todos[index] with { Done = true, Reason = item.Reason };
                count++;
            }
        }

        return $"Completed {count} item(s).";
    }

    [Description("Remove todo items that are no longer needed.")]
    private string Remove(int[] ids) => $"Removed {_todos.RemoveAll(t => ids.Contains(t.Id))} item(s).";

    [Description("List the todo items still open.")]
    private List<Todo> GetRemaining() => _todos.Where(t => !t.Done).ToList();

    [Description("List all todo items, including completed ones.")]
    private List<Todo> GetAll() => _todos.ToList();
}
