using Core.Domain;
using Core.Storage;

namespace Core.Tests;

public class BookStoreTests
{
    private static Book B(string id, string isbn) => Book.Create(id, isbn, "Назва", 2000, "Автор");

    [Fact]
    public void Add_ThenGetById_ReturnsSameBook_IgnoringIdCase()
    {
        var store = new InMemoryBookStore();
        var book = B("B-X1", "9789660000991");
        store.Add(book);
        Assert.Same(book, store.GetById("b-x1"));
    }

    [Fact]
    public void Add_DuplicateId_ThrowsDomainException()
    {
        var store = new InMemoryBookStore();
        store.Add(B("B-X1", "9789660000991"));
        Assert.Throws<DomainException>(() => store.Add(B("B-X1", "9789660000992")));
    }

    [Fact]
    public void Add_DuplicateIsbn_ThrowsDomainException()
    {
        var store = new InMemoryBookStore();
        store.Add(B("B-X1", "9789660000991"));
        Assert.Throws<DomainException>(() => store.Add(B("B-X2", "978-966-00-0099-1")));
    }

    [Fact]
    public void Remove_ExistingBook_ReturnsTrue_ThenBookIsGone()
    {
        var store = new InMemoryBookStore();
        store.Add(B("B-X1", "9789660000991"));
        Assert.True(store.Remove("B-X1"));
        Assert.Null(store.GetById("B-X1"));
        Assert.False(store.Remove("B-X1"));
    }

    [Fact]
    public void ParallelAdd_FromManyThreads_KeepsAllBooks()
    {
        var store = new InMemoryBookStore();
        Parallel.For(0, 500, i => store.Add(B($"P-{i}", $"978{i:D10}")));
        Assert.Equal(500, store.List().Count);
    }
}