using Core;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// ЛАБ 11: початкові дані для Development (лише якщо таблиця книг порожня).
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (!db.Database.GetMigrations().Any()) return;   // міграцій ще немає, сідити нікуди
        if (await db.Books.AnyAsync(ct)) return;          // дані вже є

        var copies = SampleData.BookCopies().ToList();
        foreach (var book in SampleData.Catalog())
        {
            var row = new BookRow
            {
                Id = book.Id, Isbn = book.Isbn, Title = book.Title,
                Author = book.Author, Year = book.Year, CopiesCount = book.Copies
            };
            foreach (var c in copies.Where(x => x.Isbn == book.Isbn))
                row.CopyRows.Add(new CopyRow
                {
                    InventoryNumber = c.Id,
                    Condition = "Хороший",
                    IsIssued = c.IsIssued
                });
            db.Books.Add(row);
        }
        await db.SaveChangesAsync(ct);
    }
}