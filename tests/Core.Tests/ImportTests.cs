using Core.Import;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

public class ImportTests
{
    private const string TwoValid = """
        [
          { "id": "B-101", "isbn": "978-966-03-5548-1", "title": "Кобзар", "year": 1840 },
          { "id": "B-102", "isbn": "978-966-03-7266-2", "title": "Лісова пісня", "year": 1911 }
        ]
        """;

    private const string SecondInvalid = """
        [
          { "id": "B-101", "isbn": "978-966-03-5548-1", "title": "Кобзар", "year": 1840 },
          { "id": "B-102", "isbn": "", "title": "Без ISBN", "year": 1911 }
        ]
        """;

    // Створює тимчасовий файл, віддає шлях тесту і ЗАВЖДИ видаляє файл (навіть якщо тест упав)
    private static async Task WithTempFile(string json, Func<string, Task> test)
    {
        var path = Path.Combine(Path.GetTempPath(), $"crossapp-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, json);
        try { await test(path); }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task LoadAsync_AlreadyCancelledToken_ThrowsOperationCanceled()
    {
        await WithTempFile(TwoValid, async path =>
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();                                  // токен скасовано ДО виклику

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new JsonCatalogImporter().LoadAsync(path, cts.Token));
        });
    }

    [Fact]
    public async Task ImportAsync_InvalidRecord_ThrowsDomainException_AndStoreStaysEmpty()
    {
        await WithTempFile(SecondInvalid, async path =>
        {
            var service = new LendingService(new InMemoryBookCopyStore());

            var ex = await Assert.ThrowsAsync<DomainException>(
                () => service.ImportAsync(new JsonCatalogImporter(), path));

            Assert.Contains("Запис 2", ex.Message);                 // номер поганого запису
            Assert.IsType<ArgumentException>(ex.InnerException);    // першопричину збережено
            Assert.Empty(service.All());                            // перший (добрий) запис теж не потрапив
        });
    }

    [Fact]
    public async Task ImportAsync_RunTwice_IsIdempotent()
    {
        await WithTempFile(TwoValid, async path =>
        {
            var service = new LendingService(new InMemoryBookCopyStore());
            var importer = new JsonCatalogImporter();

            var first = await service.ImportAsync(importer, path);
            var second = await service.ImportAsync(importer, path);

            Assert.Equal(2, first);
            Assert.Equal(0, second);                       // усе вже є, нічого не додано
            Assert.Equal(2, service.All().Count);          // дублів немає
        });
    }

    [Fact]
    public async Task ImportAsync_LinkedTokenCancelledByOneSource_Throws()
    {
        await WithTempFile(TwoValid, async path =>
        {
            using var user = new CancellationTokenSource();
            using var timeout = new CancellationTokenSource();
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(user.Token, timeout.Token);
            timeout.Cancel();                              // скасувало лише ОДНЕ з двох джерел

            Assert.True(linked.IsCancellationRequested);   // зв'язаний токен теж скасований
            var service = new LendingService(new InMemoryBookCopyStore());

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => service.ImportAsync(new JsonCatalogImporter(), path, linked.Token));
        });
    }

        [Fact]
    public async Task ImportStreamAsync_AddsRecords_AndSkipsExisting()
    {
        await WithTempFile(TwoValid, async path =>
        {
            var service = new LendingService(new InMemoryBookCopyStore());
            var importer = new JsonCatalogImporter();

            var first = await service.ImportStreamAsync(importer, path);
            var second = await service.ImportStreamAsync(importer, path);

            Assert.Equal(2, first);
            Assert.Equal(0, second);                       // ідемпотентність і для потокового імпорту
        });
    }

    [Fact]
    public async Task ImportStreamAsync_CancelledToken_Throws()
    {
        await WithTempFile(TwoValid, async path =>
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var service = new LendingService(new InMemoryBookCopyStore());

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => service.ImportStreamAsync(new JsonCatalogImporter(), path, cts.Token));
        });
    }
}