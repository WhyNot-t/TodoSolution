using System.Text.Json;

namespace Todo.Core;

public sealed class TodoList
{
    private readonly List<TodoItem> _items = new();
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public IReadOnlyList<TodoItem> Items => _items.AsReadOnly();
    public int Count => _items.Count;

    public TodoItem Add(string title)
    {
        var item = new TodoItem(title);
        _items.Add(item);
        return item;
    }

    public bool Remove(Guid id) => _items.RemoveAll(item => item.Id == id) != 0;

    public IEnumerable<TodoItem> Find(string? substring) =>
        _items.Where(item => item.Title.Contains(substring ?? "", StringComparison.OrdinalIgnoreCase));

    public void Save(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string destination = Path.GetFullPath(path);
        string temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temp))
                JsonSerializer.Serialize(stream, _items, Options);

            File.Move(temp, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }

    public void Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = File.OpenRead(path);
        List<TodoItem?> loaded;
        try
        {
            loaded = JsonSerializer.Deserialize<List<TodoItem?>>(stream, Options)
                ?? throw new JsonException("Ожидался массив задач.");
        }
        catch (ArgumentException error)
        {
            throw new JsonException("Некорректный идентификатор или название задачи.", error);
        }

        // Заменяем текущий список только после проверки всего файла.
        var ids = new HashSet<Guid>();
        var validated = new List<TodoItem>(loaded.Count);
        foreach (var item in loaded)
        {
            if (item is null || !ids.Add(item.Id))
                throw new JsonException("Пустая задача или повтор идентификатора.");
            validated.Add(item);
        }

        _items.Clear();
        _items.AddRange(validated);
    }
}
