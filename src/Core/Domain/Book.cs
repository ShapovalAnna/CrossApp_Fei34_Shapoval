namespace Core.Domain;

// ЛАБ 10: книга для API (isbn, назва, автор, рік, кількість примірників).
// Як і BookCopy: приватний конструктор + фабрика Create з перевірками.
public sealed class Book
{
    public string Id { get; }
    public string Isbn { get; }
    public string Title { get; }
    public string Author { get; }
    public int Year { get; }
    public int Copies { get; }

    private Book(string id, string isbn, string title, string author, int year, int copies)
    {
        Id = id;
        Isbn = isbn;
        Title = title;
        Author = author;
        Year = year;
        Copies = copies;
    }

    public static Book Create(string id, string isbn, string title, string author, int year, int copies)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор книги обов'язковий", nameof(id));
        if (string.IsNullOrWhiteSpace(isbn))
            throw new ArgumentException("ISBN не може бути порожнім", nameof(isbn));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Назва не може бути порожньою", nameof(title));
        if (string.IsNullOrWhiteSpace(author))
            throw new ArgumentException("Автор не може бути порожнім", nameof(author));
        if (year < 1450 || year > DateTime.UtcNow.Year)
            throw new ArgumentException($"Рік має бути від 1450 до {DateTime.UtcNow.Year}", nameof(year));
        if (copies < 0)
            throw new ArgumentException("Кількість примірників не може бути від'ємною", nameof(copies));

        return new Book(id.Trim(), isbn.Trim(), title.Trim(), author.Trim(), year, copies);
    }
}