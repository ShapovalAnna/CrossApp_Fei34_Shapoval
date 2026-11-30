using Core.Abstractions;
using Core.Domain;
using Core.Dto;
//файлове сховище
namespace Core.Storage;

public sealed class FileBookCopyStore(string path) : IBookCopyStore
{
    private readonly Dictionary<string, BookCopy> _cache = new(StringComparer.OrdinalIgnoreCase); //кеш - робочий словник у пам'яті
    private readonly string _path = Path.GetFullPath(path);
    private bool _loaded;

    private void EnsureLoaded() //Якщо файл є, читає JSON і перетворює кожен BookCopyDto на BookCopy через FromDto
    {
        if (_loaded) return;
        if (File.Exists(_path))
        {
            var dtos = JsonFile.Read<List<BookCopyDto>>(_path) ?? [];       // ЛАБ 9: спільні опції й зрозуміла помилка
            foreach (var dto in dtos) { var c = BookCopy.FromDto(dto); _cache[c.Id] = c; }   // FromDto повторно перевіряє інваріанти
        }
        _loaded = true;
    }

    // ЛАБ 9: атомарний запис (.tmp + File.Move) замість WriteAllText прямо у файл
    private void Flush() =>
        JsonFile.WriteAtomic(_path, _cache.Values.Select(c => c.ToDto()).ToList());

    // ЛАБ 9: експорт усієї колекції одним записом. Старий файл не читаємо, його буде повністю замінено.
    public void ReplaceAll(IEnumerable<BookCopy> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _cache.Clear();
        foreach (var c in items) _cache[c.Id] = c;
        _loaded = true;
        Flush();
    }

    //List і GetById читають лише кеш, файл вони не відкривають
    public IReadOnlyList<BookCopy> List() { EnsureLoaded(); return _cache.Values.ToList(); }
    public BookCopy? GetById(string id) { EnsureLoaded(); return _cache.GetValueOrDefault(id); }

    //Add, Update, Remove змінюють кеш і одразу викликають Flush(), тому дані потрапляють на диск після кожної зміни.
    public void Add(BookCopy item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureLoaded();
        if (_cache.ContainsKey(item.Id))
            throw new InvalidOperationException($"Примірник з id={item.Id} уже існує.");
        _cache.Add(item.Id, item);
        Flush();
    }

    public void Update(BookCopy item) { EnsureLoaded(); _cache[item.Id] = item; Flush(); }

    public bool Remove(string id)
    {
        EnsureLoaded();
        if (!_cache.Remove(id)) return false;
        Flush();
        return true;
    }
}