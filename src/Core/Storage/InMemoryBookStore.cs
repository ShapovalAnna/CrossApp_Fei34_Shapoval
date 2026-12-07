using System.Collections.Concurrent;
using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

// ЛАБ 10: сховище в пам'яті. Singleton у DI: один екземпляр на всі запити одночасно,
// тому ConcurrentDictionary (потокобезпечний), а не Dictionary.
public sealed class InMemoryBookStore : IBookStore
{
    private readonly ConcurrentDictionary<string, Book> _items;

    public InMemoryBookStore(IEnumerable<Book>? seed = null)
    {
        _items = new ConcurrentDictionary<string, Book>(
            (seed ?? []).Select(b => KeyValuePair.Create(b.Id, b)),
            StringComparer.OrdinalIgnoreCase);
    }

    public Task<IReadOnlyList<Book>> ListAsync(string? author = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        IEnumerable<Book> query = _items.Values;
        if (!string.IsNullOrWhiteSpace(author))
            query = query.Where(b => b.Author.Contains(author, StringComparison.OrdinalIgnoreCase));
        IReadOnlyList<Book> result = query.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase).ToList();
        return Task.FromResult(result);
    }

    public Task<Book?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_items.TryGetValue(id, out var book) ? book : null);
    }

    public Task AddAsync(Book book, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(book);
        if (!_items.TryAdd(book.Id, book))
            throw new InvalidOperationException($"Книга з id={book.Id} уже існує.");
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(Book book, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var updated = _items.TryGetValue(book.Id, out var old) && _items.TryUpdate(book.Id, book, old);
        return Task.FromResult(updated);
    }

    public Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(_items.TryRemove(id, out _));
    }
}