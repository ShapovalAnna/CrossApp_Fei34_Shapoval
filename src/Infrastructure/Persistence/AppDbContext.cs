using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<BookRow> Books => Set<BookRow>();
    public DbSet<CopyRow> Copies => Set<CopyRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var book = modelBuilder.Entity<BookRow>();
        book.HasKey(b => b.Id);
        book.Property(b => b.Id).HasMaxLength(32);
        book.Property(b => b.Isbn).IsRequired().HasMaxLength(20);
        book.Property(b => b.Title).IsRequired().HasMaxLength(200);
        book.Property(b => b.Author).IsRequired().HasMaxLength(100);
        book.HasIndex(b => b.Isbn).IsUnique();                    // унікальний ISBN

        // 1:N: одна книга має багато примірників; видалили книгу, зникли й примірники
        book.HasMany(b => b.CopyRows).WithOne(c => c.Book)
            .HasForeignKey(c => c.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        var copy = modelBuilder.Entity<CopyRow>();
        copy.HasKey(c => c.Id);
        copy.Property(c => c.InventoryNumber).IsRequired().HasMaxLength(32);
        copy.Property(c => c.Condition).IsRequired().HasMaxLength(20);
        copy.HasIndex(c => c.InventoryNumber).IsUnique();
    }
}