using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

// The agent's notes: plain files in one folder per session
public sealed class FileMemory(string folder)
{
    private const string DescriptionSuffix = ".description";

    public static string NewSessionFolder() =>
        Path.Combine("agent-file-memory", $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid()}");

    public IEnumerable<AIFunction> Tools() =>
    [
        AIFunctionFactory.Create(Write, "file_memory_write"),
        AIFunctionFactory.Create(Read, "file_memory_read"),
        AIFunctionFactory.Create(Delete, "file_memory_delete"),
        AIFunctionFactory.Create(List, "file_memory_ls"),
        AIFunctionFactory.Create(Search, "file_memory_grep"),
        AIFunctionFactory.Create(Replace, "file_memory_replace"),
    ];

    public string Index()
    {
        var lines = List().Select(name =>
        {
            string description = PathOf(name) + DescriptionSuffix;
            return File.Exists(description) ? $"- {name}: {File.ReadAllText(description)}" : $"- {name}";
        }).ToList();

        return lines.Count == 0 ? "- none yet" : string.Join("\n", lines);
    }

    // The model chooses the file name, so it must not lead outside the folder
    private string PathOf(string fileName) =>
        fileName is not ("" or "." or "..") && fileName.IndexOfAny(['/', '\\']) < 0
            ? Path.Combine(folder, fileName)
            : throw new ArgumentException("Use a plain file name, without folders.");

    [Description("Save a note to a file, replacing it if it exists.")]
    private string Write(string fileName, string content, string? description = null)
    {
        string path = PathOf(fileName);
        Directory.CreateDirectory(folder);
        File.WriteAllText(path, content);
        if (description is null)
        {
            File.Delete(path + DescriptionSuffix);
        }
        else
        {
            File.WriteAllText(path + DescriptionSuffix, description);
        }

        return $"File '{fileName}' written.";
    }

    [Description("Read a saved note.")]
    private string Read(string fileName) => File.ReadAllText(PathOf(fileName));

    [Description("Delete a saved note.")]
    private string Delete(string fileName)
    {
        string path = PathOf(fileName);
        if (!File.Exists(path))
        {
            return $"File '{fileName}' not found.";
        }

        File.Delete(path);
        File.Delete(path + DescriptionSuffix);
        return $"File '{fileName}' deleted.";
    }

    [Description("List the saved notes.")]
    private List<string> List() => Directory.Exists(folder)
        ? Directory.GetFiles(folder)
            .Select(path => Path.GetFileName(path))
            .Where(name => !name.EndsWith(DescriptionSuffix))
            .Order()
            .ToList()
        : [];

    [Description("Search the saved notes with a regular expression.")]
    private List<string> Search(string regexPattern)
    {
        var regex = new Regex(regexPattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        return List()
            .SelectMany(name => File.ReadLines(PathOf(name))
                .Select((line, index) => (line, number: index + 1))
                .Where(x => regex.IsMatch(x.line))
                .Select(x => $"{name}:{x.number}: {x.line}"))
            .ToList();
    }

    [Description("Replace text in a saved note. The old text must appear exactly once.")]
    private string Replace(string fileName, string oldString, string newString)
    {
        string content = File.ReadAllText(PathOf(fileName));
        int first = content.IndexOf(oldString, StringComparison.Ordinal);
        if (oldString.Length == 0 || first < 0 || first != content.LastIndexOf(oldString, StringComparison.Ordinal))
        {
            return "Error: the old text must appear exactly once.";
        }

        File.WriteAllText(PathOf(fileName), content.Replace(oldString, newString));
        return $"File '{fileName}' updated.";
    }
}
