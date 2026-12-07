using System.Text.Encodings.Web;
using Api.Endpoints;
using Core;
using Core.Abstractions;
using Core.Storage;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();   // формат помилок RFC 9457

// Кирилиця у відповідях читабельна, а не \u041a...
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

// Криве тіло запиту (поганий JSON, "year":"abc") має давати 400, а не 500
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

// Сховище береться з DI параметром (делегатом), а не статично
builder.Services.AddSingleton<IBookStore>(_ => new InMemoryBookStore(SampleData.Catalog()));

var app = builder.Build();

app.UseExceptionHandler();    // виняток -> 500 ProblemDetails без stack trace
app.UseStatusCodePages();     // порожні 404/400 -> ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                // /openapi/v1.json
    app.MapScalarApiReference();     // /scalar/v1
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }));
app.MapBooks();

app.Run();