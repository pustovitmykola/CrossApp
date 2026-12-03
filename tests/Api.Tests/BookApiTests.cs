using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Abstractions;
using Core.Storage;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Tests;

public class BookApiTests
{
    // кожен тест створює власний екземпляр API з порожніми сховищами
    private static HttpClient NewClient() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.RemoveAll<IBookStore>();
            s.RemoveAll<IBookCopyStore>();
            s.AddSingleton<IBookStore>(new InMemoryBookStore());
            s.AddSingleton<IBookCopyStore>(new InMemoryBookCopyStore());
        })).CreateClient();

    private static object Body(string isbn = "978-966-00-0099-1", string title = "Тестова книга") =>
        new { isbn, title, author = "Автор", year = 2020 };

    [Fact]
    public async Task Post_ValidBook_Returns201_WithLocation()
    {
        var client = NewClient();
        var resp = await client.PostAsJsonAsync("/api/books", Body());
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        Assert.NotNull(resp.Headers.Location);
    }

    [Fact]
    public async Task Post_EmptyTitle_Returns400_WithFieldErrors()
    {
        var client = NewClient();
        var resp = await client.PostAsJsonAsync("/api/books", Body(title: ""));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("errors").TryGetProperty("title", out _));
    }

    [Fact]
    public async Task Post_DuplicateIsbn_Returns409()
    {
        var client = NewClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/books", Body())).StatusCode);
        var resp = await client.PostAsJsonAsync("/api/books", Body(isbn: "9789660000991", title: "Інша"));
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Delete_ThenGet_Returns404()
    {
        var client = NewClient();
        var created = await client.PostAsJsonAsync("/api/books", Body());
        var location = created.Headers.Location!.ToString();
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task List_InvalidPage_Returns400()
    {
        var client = NewClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/books?page=0")).StatusCode);
    }
}