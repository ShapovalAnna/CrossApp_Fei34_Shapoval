using Core;
using Core.Configuration;
using Core.Dto;
using Core.Storage;
using Microsoft.Extensions.Configuration;

namespace Cli;

// ЛАБ 9: підкоманди (виконуються й завершують програму):
//   config   показує, які налаштування діють і звідки береться файл даних
//   export   записує колекцію в JSON (catalog.json + editions.json)
//   import   читає колекцію з JSON назад
// Коди завершення: 0 успіх, 1 немає файлу, 3 некоректний запис, 4 пошкоджений JSON, 5 помилка вводу-виводу.
public static class CatalogCommands
{
    public static int Run(string command, IConfiguration config, AppOptions options, StorageOptions storage)
    {
        var dataFile = storage.ResolveFullPath(AppContext.BaseDirectory);
        var editionsFile = Path.Combine(Path.GetDirectoryName(dataFile)!, "editions.json");
        var apiKey = config["Integration:ApiKey"];     // секрет: user-secrets або змінна середовища

        try
        {
            switch (command)
            {
                case "config":
                    Console.WriteLine($"Профіль          : {options.EnvironmentName}");
                    Console.WriteLine($"Рівень логу      : {options.Logging.MinimumLevel}");
                    Console.WriteLine($"Storage:DataPath : {storage.DataPath}");
                    Console.WriteLine($"Файл даних       : {dataFile}");
                    Console.WriteLine($"Library:LoanDays : {options.Library.LoanDays}");
                    Console.WriteLine(ApiKeyLine(apiKey));
                    return 0;

                case "export":
                {
                    Console.WriteLine($"Файл даних : {dataFile}");
                    Console.WriteLine(ApiKeyLine(apiKey));

                    var copies = SampleData.BookCopies().ToList();
                    new FileBookCopyStore(dataFile).ReplaceAll(copies);      // усі примірники одним атомарним записом

                    // варіант «Бібліотека»: видання з кількістю примірників (isbn, title, author, year, copies)
                    var editions = SampleData.Books()
                        .Select(b => new EditionDto(b.Isbn, b.Title, b.Author, b.Year,
                                                    copies.Count(c => c.Isbn == b.Isbn)))
                        .ToList();
                    JsonFile.WriteAtomic(editionsFile, editions);

                    Console.WriteLine($"Експортовано {copies.Count} примірників і {editions.Count} видань.");
                    return 0;
                }

                case "import":
                {
                    Console.WriteLine($"Файл даних : {dataFile}");
                    Console.WriteLine(ApiKeyLine(apiKey));
                    if (!File.Exists(dataFile))
                    {
                        Console.WriteLine("Файлу даних ще немає. Спочатку виконайте: export");
                        return 1;
                    }

                    var copies = new FileBookCopyStore(dataFile).List();     // читає JSON і перевіряє кожен запис
                    Console.WriteLine($"Імпортовано {copies.Count} примірників.");

                    if (File.Exists(editionsFile))
                    {
                        var editions = JsonFile.Read<List<EditionDto>>(editionsFile) ?? [];
                        Console.WriteLine($"Видань: {editions.Count}. Перші три:");
                        foreach (var e in editions.Take(3))
                            Console.WriteLine($"  {e.Title} ({e.Year}), примірників: {e.Copies}");
                    }
                    return 0;
                }

                default:
                    return 1;
            }
        }
        catch (InvalidDataException ex)
        {
            Console.WriteLine($"Файл даних пошкоджено: {ex.Message}");
            return 4;
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Запис у файлі некоректний: {ex.Message}");
            return 3;
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Помилка читання або запису файлу: {ex.Message}");
            return 5;
        }
    }

    // секрет не друкуємо, лише факт наявності і довжину
    private static string ApiKeyLine(string? key) =>
        key is null ? "ApiKey: не заданий" : $"ApiKey: присутній, довжина {key.Length}";
}
