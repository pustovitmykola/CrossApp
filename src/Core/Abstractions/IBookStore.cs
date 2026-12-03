using Core.Domain;

namespace Core.Abstractions;

/// <summary>Контракт сховища видань.</summary>
public interface IBookStore
{
    IReadOnlyList<Book> List();
    Book? GetById(string id);
    void Add(Book book);        // дубль id або ISBN -> DomainException
    bool Update(Book book);     // false, якщо запису немає; дубль ISBN в іншій книзі -> DomainException
    bool Remove(string id);     // false, якщо запису немає
}