using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfBookStore(AppDbContext db) : IBookStore
{
    // Рядок БД -> доменна книга лише через Book.Create, щоб діяли всі перевірки домену
    private static Book ToDomain(BookRow row) =>
        Book.Create(row.Id, row.Isbn, row.Title, row.Author, row.Year, row.CopiesCount);

    private static BookRow ToRow(Book b) => new()
    {
        Id = b.Id, Isbn = b.Isbn, Title = b.Title,
        Author = b.Author, Year = b.Year, CopiesCount = b.Copies
    };

    public async Task<IReadOnlyList<Book>> ListAsync(string? author = null, CancellationToken ct = default)
    {
        // читання: AsNoTracking, бо змінювати ці рядки ми не збираємося
        var rows = await db.Books.AsNoTracking().OrderBy(x => x.Title).ToListAsync(ct);
        var books = rows.Select(ToDomain);

        // Фільтр за автором робимо в пам'яті: LIKE/Contains у SQLite не ігнорує регістр
        // для кирилиці, а в лабі 10 ?author=франко знаходив «Франко».
        if (!string.IsNullOrWhiteSpace(author))
            books = books.Where(b => b.Author.Contains(author, StringComparison.OrdinalIgnoreCase));

        return books.ToList();
    }

    public async Task<Book?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return row is null ? null : ToDomain(row);
    }

    public async Task AddAsync(Book book, CancellationToken ct = default)
    {
        db.Books.Add(ToRow(book));
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(Book book, CancellationToken ct = default)
    {
        // запис: беремо відстежуваний рядок, міняємо поля, SaveChanges формує UPDATE
        var row = await db.Books.SingleOrDefaultAsync(x => x.Id == book.Id, ct);
        if (row is null) return false;

        row.Isbn = book.Isbn;
        row.Title = book.Title;
        row.Author = book.Author;
        row.Year = book.Year;
        row.CopiesCount = book.Copies;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Books.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return false;

        db.Books.Remove(row);                 // примірники видаляються каскадом
        await db.SaveChangesAsync(ct);
        return true;
    }
}