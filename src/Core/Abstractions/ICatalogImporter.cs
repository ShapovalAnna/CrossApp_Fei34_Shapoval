using Core.Domain;

namespace Core.Abstractions;

// ЛАБ 8: асинхронний контракт імпорту каталогу. Core знає лише його, а як читається файл, вирішує реалізація.
public interface ICatalogImporter
{
    // читає весь файл і повертає всі примірники одним списком (або кидає виняток, нічого не повернувши)
    Task<IReadOnlyList<BookCopy>> LoadAsync(string path, CancellationToken ct = default);

    // ЛАБ 8, додаткове 1: потоковий варіант, записи віддаються по одному
    IAsyncEnumerable<BookCopy> LoadStreamAsync(string path, CancellationToken ct = default);
}