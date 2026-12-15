using System.Text.Encodings.Web;
using Api.Endpoints;
using Core.Abstractions;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();   // формат помилок RFC 9457

// Кирилиця у відповідях читабельна, а не \u041a...
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

// Криве тіло запиту (поганий JSON, "year":"abc") має давати 400, а не 500
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

// ЛАБ 11: рядок підключення з конфігурації; відносний шлях робимо абсолютним
var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (!Path.IsPathRooted(csb.DataSource))
{
    // Рахуємо від теки, де лежить Api.dll: і dotnet run, і dotnet ef бачать один і той самий файл
    var appDir = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
    var full = Path.Combine(appDir, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

// DbContext живе один HTTP-запит (Scoped), сховище поверх нього теж Scoped
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IBookStore, EfBookStore>();

var app = builder.Build();

// У Development схема оновлюється міграціями при старті; у Production це робить dotnet ef database update
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
    Console.WriteLine($"[БД] {csb.DataSource}");
}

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