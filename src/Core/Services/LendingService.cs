using Core.Abstractions;
using Core.Domain;
using Core.Events; // ЛАБ 6: типи події (LendingChangeKind, LendingChangedEventArgs)
//бізнес-операції
namespace Core.Services;
//конструктор
public sealed class LendingService(IBookCopyStore store, INotificationSink? sink = null) //Dependency Inversion (DIP) (LendingService і обидва сховища залежать від IBookCopyStore)
{
    //забороняє передавати налл
    private readonly IBookCopyStore _store = store ?? throw new ArgumentNullException(nameof(store));
    // ЛАБ 6, додаткове 1: канал сповіщення (може бути null, тоді сповіщень через нього немає)
    private readonly INotificationSink? _sink = sink;
    // подія. Сервіс лише повідомляє щось сталося, а що з цим робити, вирішують підписники (Cli, пізніше Api і Blazor).
    public event EventHandler<LendingChangedEventArgs>? Changed; 

    // єдине місце, де піднімається подія.
        private void OnChanged(string copyId, LendingChangeKind kind,
                           string? readerId = null, DateOnly? dueDate = null)
    {
        // варіант 1: подія (підписників може бути багато, вони підключаються самі)
        Changed?.Invoke(this, new LendingChangedEventArgs(copyId, kind, readerId, dueDate));

        // варіант 2 (ЛАБ 6, додаткове 1): інтерфейс, переданий через конструктор
        var text = kind == LendingChangeKind.CopyIssued
            ? $"{kind} {copyId}: читач {readerId}, до {dueDate:dd.MM.yyyy}"
            : $"{kind} {copyId}";
        _sink?.Notify(text);
    }
//AddBook(isbn). Генерує короткий id. створює примірник через BookCopy.Create (там перевіряється ISBN) і додає в сховище.
    public BookCopy AddBook(string isbn)
    {
        var copy = BookCopy.Create(Guid.NewGuid().ToString("N")[..8], isbn);
        _store.Add(copy);
        OnChanged(copy.Id, LendingChangeKind.BookAdded); // ЛАБ 6: після успішного Add, не до
        return copy;
    }
//IssueCopy(id) і ReturnCopy(id). Знаходять примірник (?? throw, якщо його немає),
// викликають метод сутності (Issue() чи Return(), правила перевіряє сама сутність)
// зберігають через Update.
    // ЛАБ 6: readerId і dueDate необов'язкові, щоб старі виклики з лаби 5 працювали без змін
    public void IssueCopy(string id, string? readerId = null, DateOnly? dueDate = null)
    {
                var copy = _store.GetById(id) ?? throw new DomainException($"Немає запису з id={id}.");   // БУЛО: InvalidOperationException
        copy.Issue();       // якщо інваріант кине виняток, до події не дійде
        _store.Update(copy);
        OnChanged(copy.Id, LendingChangeKind.CopyIssued, readerId, dueDate); // ЛАБ 6: після успішної зміни
    }

    public void ReturnCopy(string id)
    {
                var copy = _store.GetById(id) ?? throw new DomainException($"Немає запису з id={id}.");   // БУЛО: InvalidOperationException
        copy.Return();
        _store.Update(copy);
        OnChanged(copy.Id, LendingChangeKind.CopyReturned); // ЛАБ 6: після успішної зміни
    }
//All() і Find(id). передають виклик сховищу.
    public IReadOnlyList<BookCopy> All() => _store.List();
    public BookCopy? Find(string id) => _store.GetById(id);

    //лаб5 друге додаткове Пошук з параметром
    //Бере List() і відфільтровує за умовою, яку передано лямбдою
    // ЛАБ 6 (крок 7): Func замість події, бо тут треба повернути значення
    public IReadOnlyList<BookCopy> Search(Func<BookCopy, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _store.List().Where(predicate).ToList();
    }

    
    // ЛАБ 8: асинхронний імпорт. Імпортер приходить параметром (ручний DI),
    // подія Changed піднімається для кожного доданого запису (лаб 6).
    public async Task<int> ImportAsync(ICatalogImporter importer, string path,
                                       CancellationToken ct = default, IProgress<int>? progress = null) 
    {
        ArgumentNullException.ThrowIfNull(importer);
        //Сервіс передає той самий токен у LoadAsync і далі рядок 82
        var items = await importer.LoadAsync(path, ct);   // увесь файл прочитано й перевірено, ще нічого не додано

        var added = 0;
        var lastPercent = -1;
        for (var i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested(); //сам перевіряє його в циклі додавання
            var copy = items[i];
            if (_store.GetById(copy.Id) is null)          // ідемпотентність: що вже є, пропускаємо
            {
                _store.Add(copy);
                OnChanged(copy.Id, LendingChangeKind.BookAdded);
                added++;
            }

            // ДОДАТКОВЕ 3: хід імпорту у відсотках (звітуємо лише коли відсоток змінився)
            var percent = (int)((i + 1) * 100L / items.Count);
            if (percent != lastPercent)
            {
                lastPercent = percent;
                progress?.Report(percent);
            }
        }
        return added;
    }

    // ДОДАТКОВЕ 1: потоковий імпорт. Записи додаються по одному, увесь файл у пам'яті не лежить.
    public async Task<int> ImportStreamAsync(ICatalogImporter importer, string path, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);

        var added = 0;
        await foreach (var copy in importer.LoadStreamAsync(path).WithCancellation(ct))
        {
            if (_store.GetById(copy.Id) is not null) continue;
            _store.Add(copy);
            OnChanged(copy.Id, LendingChangeKind.BookAdded);
            added++;
        }
        return added;
    }
}