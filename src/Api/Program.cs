using System.Text.Encodings.Web;
using Api.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core.Abstractions;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var set = SampleData.Report();   // 15 видань, 18 примірників
builder.Services.AddSingleton<IBookStore>(_ => new InMemoryBookStore(set.Books));
builder.Services.AddSingleton<IBookCopyStore>(_ => new InMemoryBookCopyStore(set.Copies));
builder.Services.AddScoped<IValidator<SaveBookRequest>, SaveBookRequestValidator>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.MapScalarApiReference(o => o.WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json"));
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();
// навмисний виняток для перевірки: клієнт отримує 500 у форматі ProblemDetails без stack trace
app.MapGet("/boom", (Func<IResult>)(() => throw new InvalidOperationException("boom"))).ExcludeFromDescription();
app.MapBooks();

app.Run();

public partial class Program { }
