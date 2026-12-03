using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

/// <summary>Сховище видань у пам'яті. Singleton + паралельні запити, тому всі операції під lock.</summary>
public sealed class InMemoryBookStore : IBookStore
{
    private readonly Dictionary<string, Book> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public InMemoryBookStore(IEnumerable<Book>? initial = null)
    {
        if (initial is null) return;
        foreach (var b in initial) _items[b.Id] = b;
    }

    public IReadOnlyList<Book> List() { lock (_lock) return _items.Values.ToList(); }

    public Book? GetById(string id) { lock (_lock) return _items.TryGetValue(id, out var b) ? b : null; }

    public void Add(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        lock (_lock)
        {
            if (_items.ContainsKey(book.Id))
                throw new DomainException($"Видання з id {book.Id} вже існує");
            if (_items.Values.Any(b => b.Isbn == book.Isbn))
                throw new DomainException($"Видання з ISBN {book.Isbn} вже існує");
            _items[book.Id] = book;
        }
    }

    public bool Update(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        lock (_lock)
        {
            if (!_items.ContainsKey(book.Id)) return false;
            if (_items.Values.Any(b => b.Isbn == book.Isbn && !string.Equals(b.Id, book.Id, StringComparison.OrdinalIgnoreCase)))
                throw new DomainException($"Видання з ISBN {book.Isbn} вже існує");
            _items[book.Id] = book;
            return true;
        }
    }

    public bool Remove(string id) { lock (_lock) return _items.Remove(id); }
}