namespace Api.Contracts;

/// <summary>Вхідний DTO: без id (його видає сервер) і без copies (обчислюване).</summary>
public sealed record SaveBookRequest(string? Isbn, string? Title, string? Author, int Year);

/// <summary>Вихідний DTO: copies - кількість примірників видання, якого немає в сутності Book.</summary>
public sealed record BookResponse(string Id, string Isbn, string Title, string? Author, int Year, int Copies);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);