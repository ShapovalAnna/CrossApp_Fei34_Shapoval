namespace Core.Dto;

// ЛАБ 9: видання з кількістю примірників (isbn, title, author, year, copies)
public sealed record EditionDto(string Isbn, string Title, string? Author, int Year, int Copies);
