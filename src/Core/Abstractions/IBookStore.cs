using Core.Domain;

namespace Core.Abstractions;

// ЛАБ 10: контракт сховища книг. Методи async + CancellationToken (EF Core на 11-му тижні теж async).
public interface IBookStore
{
    Task<IReadOnlyList<Book>> ListAsync(string? author = null, CancellationToken ct = default);
    Task<Book?> GetByIdAsync(string id, CancellationToken ct = default);
    Task AddAsync(Book book, CancellationToken ct = default);
    Task<bool> UpdateAsync(Book book, CancellationToken ct = default);   // false, якщо такої книги немає
    Task<bool> RemoveAsync(string id, CancellationToken ct = default);   // false, якщо такої книги немає
}