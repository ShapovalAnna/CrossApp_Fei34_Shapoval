using System.Runtime.CompilerServices;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Import;

// ЛАБ 8: асинхронний імпорт каталогу з JSON.
// Справжній async-ввід-вивід: FileStream(useAsync: true) + DeserializeAsync, без Task.Run.
public sealed class JsonCatalogImporter : ICatalogImporter
{
    // у sample.json ключі з малої літери ("id"), тому регістр ігноруємо (як у BookJsonImporter)
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public async Task<IReadOnlyList<BookCopy>> LoadAsync(string path, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();   // уже скасовано: навіть не відкриваємо файл

        await using var stream = OpenForAsyncRead(path); //відкривається потік
        var dtos = await JsonSerializer.DeserializeAsync<List<BookDto>>(stream, Options, ct) //Імпортер передає його в DeserializeAsync
                   ?? throw new DomainException($"Файл {Path.GetFileName(path)} не містить списку.");

        var result = new List<BookCopy>(dtos.Count);
        for (var i = 0; i < dtos.Count; i++)
        {
            ct.ThrowIfCancellationRequested();   // кооперативне скасування в циклі
            result.Add(ToCopy(dtos[i], i + 1));
        }
        return result;
    }

    // ДОДАТКОВЕ 1: потоковий імпорт. [EnumeratorCancellation] зливає токен, переданий у WithCancellation(...)
    public async IAsyncEnumerable<BookCopy> LoadStreamAsync(
        string path, [EnumeratorCancellation] CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        await using var stream = OpenForAsyncRead(path);
        var number = 0;
        await foreach (var dto in JsonSerializer.DeserializeAsyncEnumerable<BookDto>(stream, Options, ct))
        {
            number++;
            ct.ThrowIfCancellationRequested();
            yield return ToCopy(dto, number);
        }
    }

    private static FileStream OpenForAsyncRead(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true); //асинхронний ввід-вивід, потік не блокується

    // BookDto -> BookCopy; порушення правил домену стає DomainException з номером запису
    private static BookCopy ToCopy(BookDto? dto, int number)
    {
        if (dto is null)
            throw new DomainException($"Запис {number}: порожній елемент.");
        try
        {
            return BookCopy.Create(dto.Id, dto.Isbn);
        }
        catch (ArgumentException ex)
        {
            throw new DomainException($"Запис {number}: {ex.Message}", ex);   // inner зберігаємо
        }
    }
}