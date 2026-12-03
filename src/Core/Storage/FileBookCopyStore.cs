using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

/// <summary>Дані у JSON-файлі. Шлях приходить із конфігурації. Файл читається один раз (кеш),
/// після кожної зміни пишеться назад атомарно через JsonFile.</summary>
public class FileBookCopyStore : IBookCopyStore
{
    private readonly string _path;
    private Dictionary<string, BookCopy>? _cache;

    public FileBookCopyStore(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Шлях до файлу обов'язковий", nameof(path));
        _path = path;
    }

    // читаємо файл лише при першому зверненні
    private Dictionary<string, BookCopy> EnsureLoaded()
    {
        if (_cache is not null) return _cache;

        var loaded = new Dictionary<string, BookCopy>();
        if (File.Exists(_path))
        {
            var dtos = JsonFile.Read<List<BookCopyDto>>(_path) ?? new();
            for (int i = 0; i < dtos.Count; i++)
            {
                if (dtos[i] is null)
                    throw new DomainException($"Запис {i + 1}: порожній запис");
                try
                {
                    var copy = BookCopy.FromDto(dtos[i]);   // ті самі перевірки, що й при створенні
                    loaded[copy.Id] = copy;
                }
                catch (ArgumentException ex)
                {
                    throw new DomainException($"Запис {i + 1}: {ex.Message}", ex);
                }
            }
        }
        _cache = loaded;
        return _cache;
    }

    // записуємо кеш на диск (на диск іде DTO, а не сама сутність)
    private void Flush()
        => JsonFile.Write(_path, _cache!.Values.Select(c => c.ToDto()).ToList());

    public IReadOnlyList<BookCopy> List() => EnsureLoaded().Values.ToList();

    public BookCopy? GetById(string id)
        => EnsureLoaded().TryGetValue(id, out var c) ? c : null;

    public void Add(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var items = EnsureLoaded();
        if (items.ContainsKey(item.Id))
            throw new DomainException($"Примірник з id {item.Id} вже існує");
        items[item.Id] = item;
        Flush();
    }

    public void Update(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var items = EnsureLoaded();
        if (!items.ContainsKey(item.Id))
            throw new DomainException($"Примірник {item.Id} не знайдено, оновлювати нічого");
        items[item.Id] = item;
        Flush();
    }

    public void Remove(string id)
    {
        var items = EnsureLoaded();
        if (!items.Remove(id))
            throw new DomainException($"Примірник {id} не знайдено, видаляти нічого");
        Flush();
    }
}