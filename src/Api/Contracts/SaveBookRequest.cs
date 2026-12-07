namespace Api.Contracts;

// Вхідний DTO: те, що клієнт надсилає в POST і PUT.
public sealed record SaveBookRequest(string Isbn, string Title, string Author, int Year, int Copies)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(Isbn) || Isbn.Length > 20)
            found[nameof(Isbn)] = ["ISBN обов'язковий, до 20 символів."];
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 200)
            found[nameof(Title)] = ["Назва обов'язкова, до 200 символів."];
        if (string.IsNullOrWhiteSpace(Author) || Author.Length > 100)
            found[nameof(Author)] = ["Автор обов'язковий, до 100 символів."];
        if (Year < 1450 || Year > DateTime.UtcNow.Year)
            found[nameof(Year)] = [$"Рік має бути від 1450 до {DateTime.UtcNow.Year}."];
        if (Copies < 0 || Copies > 1000)
            found[nameof(Copies)] = ["Кількість примірників: від 0 до 1000."];

        errors = found;
        return found.Count == 0;
    }
}