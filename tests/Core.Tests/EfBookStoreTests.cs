using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Core.Tests;

public sealed class EfBookStoreTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;

    public EfBookStoreTests()
    {
        _connection.Open();   // in-memory база живе, поки відкрите з'єднання
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();   // для тестів можна обійтися без міграцій
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static Book NewBook(string id = "T-1", string isbn = "111-1", string author = "Іван Франко") =>
        Book.Create(id, isbn, "Тестова книга", author, 1900, 2);

    [Fact]
    public async Task AddAsync_ThenGetById_RestoresDomainBook()
    {
        var store = new EfBookStore(_db);
        await store.AddAsync(NewBook());

        var found = await store.GetByIdAsync("T-1");

        Assert.NotNull(found);
        Assert.Equal("111-1", found.Isbn);
        Assert.Equal("Іван Франко", found.Author);
        Assert.Equal(2, found.Copies);
    }

    [Fact]
    public async Task AddAsync_DuplicateIsbn_ThrowsDbUpdateException()
    {
        var store = new EfBookStore(_db);
        await store.AddAsync(NewBook("T-1", "111-1"));

        await Assert.ThrowsAsync<DbUpdateException>(() => store.AddAsync(NewBook("T-2", "111-1")));
    }

    [Fact]
    public async Task RemoveAsync_DeletesBookAndItsCopies()
    {
        _db.Books.Add(new BookRow
        {
            Id = "T-1", Isbn = "111", Title = "Т", Author = "А", Year = 1900, CopiesCount = 1,
            CopyRows = [new CopyRow { InventoryNumber = "C-1", Condition = "Хороший", IsIssued = false }]
        });
        await _db.SaveChangesAsync();

        var store = new EfBookStore(_db);
        Assert.True(await store.RemoveAsync("T-1"));

        Assert.Empty(_db.Copies);   // каскад: примірники зникли разом із книгою
    }

    [Fact]
    public async Task ListAsync_AuthorFilter_IgnoresCaseForCyrillic()
    {
        var store = new EfBookStore(_db);
        await store.AddAsync(NewBook("T-1", "1", "Іван Франко"));
        await store.AddAsync(NewBook("T-2", "2", "Леся Українка"));

        var found = await store.ListAsync("франко");

        Assert.Single(found);
        Assert.Equal("T-1", found[0].Id);
    }
}