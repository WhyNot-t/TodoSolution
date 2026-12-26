using System.Text.Json;
using Todo.Core;

namespace Todo.Core.Tests;

public sealed class TodoListTests : IDisposable
{
    private readonly TodoList _list = new();
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_file);

    [Fact]
    public void Add_TrimsTitleAndCreatesPendingTask()
    {
        var item = _list.Add("  Проверить сборку  ");
        Assert.Same(item, Assert.Single(_list.Items));
        Assert.Equal("Проверить сборку", item.Title);
        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.False(item.IsDone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Add_RejectsMissingTitle(string? title)
    {
        Assert.ThrowsAny<ArgumentException>(() => _list.Add(title!));
        Assert.Empty(_list.Items);
    }

    [Fact]
    public void Remove_UsesIdEvenForEqualTitles()
    {
        var first = _list.Add("Задача");
        var second = _list.Add("Задача");
        Assert.True(_list.Remove(first.Id));
        Assert.False(_list.Remove(first.Id));
        Assert.Same(second, Assert.Single(_list.Items));
    }

    [Fact]
    public void Rename_ValidatesBeforeChangingTitle()
    {
        var item = _list.Add("Черновик");
        item.Rename("  Отчёт ");
        Assert.ThrowsAny<ArgumentException>(() => item.Rename(" "));
        Assert.Equal("Отчёт", item.Title);
    }

    [Fact]
    public void MarkDone_CanBeReversed()
    {
        var item = _list.Add("Сдать работу");
        item.MarkDone();
        Assert.True(item.IsDone);
        item.MarkUndone();
        Assert.False(item.IsDone);
    }

    [Fact]
    public void Find_IgnoresCaseAndMatchesSubstrings()
    {
        var expected = _list.Add("Собрать пакет");
        _list.Add("Пройти тесты");
        Assert.Same(expected, Assert.Single(_list.Find("ПАК")));
        Assert.Empty(_list.Find("релиз"));
        Assert.Equal(2, _list.Find(null).Count());
    }

    [Fact]
    public void SaveAndLoad_RestoreIdsOrderTitlesAndStatus()
    {
        var first = _list.Add("Проверить \"версию\"");
        first.MarkDone();
        var second = _list.Add("Опубликовать");
        _list.Save(_file);

        var restored = new TodoList();
        restored.Add("Заменить при загрузке");
        restored.Load(_file);
        Assert.Equal(2, restored.Count);
        Assert.Equal(first.Id, restored.Items[0].Id);
        Assert.Equal(first.Title, restored.Items[0].Title);
        Assert.True(restored.Items[0].IsDone);
        Assert.False(restored.Items[1].IsDone);
        Assert.True(restored.Remove(second.Id));
    }

    [Fact]
    public void Save_OverwritesPreviousFileWithEmptyList()
    {
        _list.Add("Задача");
        _list.Save(_file);
        new TodoList().Save(_file);
        _list.Load(_file);
        Assert.Empty(_list.Items);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{}]")]
    public void Load_InvalidJsonPreservesExistingList(string json)
    {
        var original = _list.Add("Исходная задача");
        File.WriteAllText(_file, json);
        Assert.Throws<JsonException>(() => _list.Load(_file));
        Assert.Same(original, Assert.Single(_list.Items));
    }

    [Fact]
    public void Load_RejectsDuplicateIds()
    {
        var item = _list.Add("Повтор");
        File.WriteAllText(_file, JsonSerializer.Serialize(new[] { item, item }));
        Assert.Throws<JsonException>(() => _list.Load(_file));
        Assert.Same(item, Assert.Single(_list.Items));
    }

    [Fact]
    public void Load_MissingFilePreservesExistingList()
    {
        var item = _list.Add("Не потерять");
        Assert.Throws<FileNotFoundException>(() => _list.Load(_file));
        Assert.Same(item, Assert.Single(_list.Items));
    }
}
