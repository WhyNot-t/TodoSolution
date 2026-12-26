using System.Text.Json.Serialization;

namespace Todo.Core;

public sealed class TodoItem
{
    public Guid Id { get; }
    public string Title { get; private set; }
    public bool IsDone { get; private set; }

    public TodoItem(string title) : this(Guid.NewGuid(), title, false) { }

    [JsonConstructor]
    public TodoItem(Guid id, string title, bool isDone)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Нужен непустой идентификатор.", nameof(id));

        Id = id;
        Title = Normalize(title);
        IsDone = isDone;
    }

    public void MarkDone() => IsDone = true;
    public void MarkUndone() => IsDone = false;
    public void Rename(string newTitle) => Title = Normalize(newTitle);

    private static string Normalize(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return title.Trim();
    }
}
