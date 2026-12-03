using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class BookEndpoints
{
    public static void MapBooks(this WebApplication app)
    {
        var g = app.MapGroup("/api/books").WithTags("Books");
        g.MapGet("/", List);
        g.MapGet("/{id}", GetById);
        g.MapPost("/", Create).AddEndpointFilter<ValidationFilter<SaveBookRequest>>();
        g.MapPut("/{id}", Replace).AddEndpointFilter<ValidationFilter<SaveBookRequest>>();
        g.MapDelete("/{id}", Delete);
    }

    private static BookResponse ToResponse(Book b, IBookCopyStore copies) =>
        new(b.Id, b.Isbn, b.Title, b.Author, b.Year, copies.List().Count(c => c.Isbn == b.Isbn));

    private static Results<Ok<PagedResponse<BookResponse>>, ValidationProblem> List(
        IBookStore books, IBookCopyStore copies, string? author, string? search, int page = 1, int pageSize = 20)
    {
        var errors = new Dictionary<string, string[]>();
        if (page < 1) errors["page"] = ["page має бути не менше 1."];
        if (pageSize is < 1 or > 100) errors["pageSize"] = ["pageSize має бути в межах 1..100."];
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        const StringComparison ic = StringComparison.OrdinalIgnoreCase;
        IEnumerable<Book> q = books.List();
        if (!string.IsNullOrWhiteSpace(author))
        {
            var a = author.Trim();
            q = q.Where(b => b.Author?.Contains(a, ic) == true);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            var isbnKey = s.Replace("-", "");
            q = q.Where(b => b.Title.Contains(s, ic)
                          || b.Author?.Contains(s, ic) == true
                          || (isbnKey.Length > 0 && b.Isbn.Contains(isbnKey, ic)));
        }

        var ordered = q.OrderBy(b => b.Title, StringComparer.InvariantCultureIgnoreCase)
                       .ThenBy(b => b.Id, StringComparer.Ordinal).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(b => ToResponse(b, copies)).ToList();
        return TypedResults.Ok(new PagedResponse<BookResponse>(items, ordered.Count, page, pageSize));
    }

    private static Results<Ok<BookResponse>, NotFound> GetById(string id, IBookStore books, IBookCopyStore copies) =>
        books.GetById(id) is { } b ? TypedResults.Ok(ToResponse(b, copies)) : TypedResults.NotFound();

    private static Results<Created<BookResponse>, ValidationProblem> Create(
        SaveBookRequest r, IBookStore books, IBookCopyStore copies)
    {
        var id = $"B-{Guid.NewGuid():N}"[..10];
        Book book;
        try { book = Book.Create(id, r.Isbn!, r.Title!, r.Year, r.Author); }
        catch (ArgumentException ex) { return Problem(ex); }

        books.Add(book);   // дубль ISBN -> DomainException -> 409 (DomainExceptionHandler)
        return TypedResults.Created($"/api/books/{book.Id}", ToResponse(book, copies));
    }

    private static Results<Ok<BookResponse>, NotFound, ValidationProblem> Replace(
        string id, SaveBookRequest r, IBookStore books, IBookCopyStore copies)
    {
        var existing = books.GetById(id);
        if (existing is null) return TypedResults.NotFound();

        Book book;
        try { book = Book.Create(existing.Id, r.Isbn!, r.Title!, r.Year, r.Author); }
        catch (ArgumentException ex) { return Problem(ex); }

        books.Update(book);
        return TypedResults.Ok(ToResponse(book, copies));
    }

    private static Results<NoContent, NotFound> Delete(string id, IBookStore books) =>
        books.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound();

    private static ValidationProblem Problem(ArgumentException ex) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            [string.IsNullOrEmpty(ex.ParamName) ? "body" : ex.ParamName] = [ex.Message]
        });
}