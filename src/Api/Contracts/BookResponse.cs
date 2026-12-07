namespace Api.Contracts;

// Вихідний DTO: те, що бачить клієнт. Назва BookResponse, бо BookDto вже є в Core (для імпорту).
public sealed record BookResponse(string Id, string Isbn, string Title, string Author, int Year, int Copies);