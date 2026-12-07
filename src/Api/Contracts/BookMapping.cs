using Core.Domain;

namespace Api.Contracts;

public static class BookMapping
{
    public static BookResponse ToResponse(this Book book) =>
        new(book.Id, book.Isbn, book.Title, book.Author, book.Year, book.Copies);
}