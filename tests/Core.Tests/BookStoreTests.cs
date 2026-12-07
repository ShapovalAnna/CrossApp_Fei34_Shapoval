using Core.Domain;
using Core.Storage;

namespace Core.Tests;

public class BookStoreTests
{
    private static Book NewBook(string id = "T-1", string isbn = "111-1", string author = "Іван Франко", int copies = 2) =>
        Book.Create(id, isbn, "Тестова книга", author, 1900, copies);

    [Fact]
    public void Create_EmptyTitle_Throws() =>
        Assert.Throws<ArgumentException>(() => Book.Create("T-1", "111", "  ", "Автор", 1900, 1));

    [Fact]
    public void Create_NegativeCopies_Throws() =>
        Assert.Throws<ArgumentException>(() => NewBook(copies: -1));

    [Fact]
    public void Catalog_Has13Books_WithCopiesFromSampleData()
    {
        var books = SampleData.Catalog().ToList();

        Assert.Equal(13, books.Count);
        Assert.Equal(3, books.Single(b => b.Id == "B-001").Copies);
        Assert.Equal(0, books.Single(b => b.Id == "B-012").Copies);
    }

    [Fact]
    public async Task AddAsync_ThenGetById_ReturnsSameBook()
    {
        var store = new InMemoryBookStore();
        var book = NewBook();

        await store.AddAsync(book);

        Assert.Same(book, await store.GetByIdAsync("T-1"));
    }

    [Fact]
    public async Task AddAsync_DuplicateId_Throws()
    {
        var store = new InMemoryBookStore();
        await store.AddAsync(NewBook());

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddAsync(NewBook()));
    }

    [Fact]
    public async Task ListAsync_FilterByAuthor_IgnoresCase()
    {
        var store = new InMemoryBookStore([NewBook("T-1", "1", "Іван Франко"), NewBook("T-2", "2", "Леся Українка")]);

        var found = await store.ListAsync("франко");

        Assert.Single(found);
        Assert.Equal("T-1", found[0].Id);
    }

    [Fact]
    public async Task RemoveAsync_Missing_ReturnsFalse()
    {
        var store = new InMemoryBookStore();
        Assert.False(await store.RemoveAsync("нема"));
    }

    [Fact]
    public async Task UpdateAsync_Missing_ReturnsFalse()
    {
        var store = new InMemoryBookStore();
        Assert.False(await store.UpdateAsync(NewBook("нема")));
    }

    [Fact]
    public async Task ListAsync_CancelledToken_Throws()
    {
        var store = new InMemoryBookStore();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.ListAsync(null, cts.Token));
    }
}
