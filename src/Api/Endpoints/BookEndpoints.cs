using System.Security.Cryptography;
using Api.Contracts;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static void MapBooks(this WebApplication app)
    {
        var group = app.MapGroup("/api/books").WithTags("Books");

        // 1. Список (+ фільтр ?author=...)
        group.MapGet("/", async (string? author, IBookStore store, CancellationToken ct) =>
        {
            var books = await store.ListAsync(author, ct);
            return TypedResults.Ok(books.Select(b => b.ToResponse()).ToList());
        });

        // 2. Одна книга
        group.MapGet("/{id}", async Task<Results<Ok<BookResponse>, NotFound>>
            (string id, IBookStore store, CancellationToken ct) =>
        {
            var found = await store.GetByIdAsync(id, ct);
            if (found is null) return TypedResults.NotFound();
            return TypedResults.Ok(found.ToResponse());
        });

        // 3. Створити: 201 + Location, 400 при помилках, 409 при дублі ISBN
        group.MapPost("/", async Task<Results<Created<BookResponse>, ValidationProblem, Conflict<ProblemDetails>>>
            (SaveBookRequest request, IBookStore store, CancellationToken ct) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            var all = await store.ListAsync(null, ct);
            if (all.Any(b => string.Equals(b.Isbn, request.Isbn.Trim(), StringComparison.OrdinalIgnoreCase)))
                return TypedResults.Conflict(new ProblemDetails
                {
                    Title = "Книга з таким ISBN уже існує.",
                    Status = StatusCodes.Status409Conflict
                });

            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Book.Create(id, request.Isbn, request.Title, request.Author, request.Year, request.Copies);
            await store.AddAsync(created, ct);
            return TypedResults.Created($"/api/books/{created.Id}", created.ToResponse());
        });

        // 4. Замінити: PUT повністю замінює ресурс
        group.MapPut("/{id}", async Task<Results<Ok<BookResponse>, NotFound, ValidationProblem>>
            (string id, SaveBookRequest request, IBookStore store, CancellationToken ct) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            var existing = await store.GetByIdAsync(id, ct);
            if (existing is null) return TypedResults.NotFound();

            var replacement = Book.Create(existing.Id, request.Isbn, request.Title, request.Author, request.Year, request.Copies);
            if (!await store.UpdateAsync(replacement, ct)) return TypedResults.NotFound();
            return TypedResults.Ok(replacement.ToResponse());
        });

        // 5. Видалити: 204 або 404
        group.MapDelete("/{id}", async Task<Results<NoContent, NotFound>>
            (string id, IBookStore store, CancellationToken ct) =>
        {
            if (await store.RemoveAsync(id, ct)) return TypedResults.NoContent();
            return TypedResults.NotFound();
        });
    }
}