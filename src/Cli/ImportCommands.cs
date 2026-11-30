using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Core;
using Core.Import;
using Core.Services;
using Core.Storage;

namespace Cli;

// ЛАБ 8: асинхронні підкоманди.
//   async-import [файл] [--timeout-ms N]   імпорт усього файлу
//   async-stream [файл] [--timeout-ms N]   потоковий імпорт (додаткове 1)
//   async-generate [кількість]             створює великий data/big.json для демонстрації скасування
public static class ImportCommands
{
    public static async Task<int> RunAsync(string command, string[] args)
    {
        switch (command)
        {
            case "async-import":
                return await RunImportAsync(args, stream: false);
            case "async-stream":
                return await RunImportAsync(args, stream: true);
            case "async-generate":
                return await GenerateAsync(args);
            default:
                Console.WriteLine("async-import [файл] [--timeout-ms N] | async-stream [файл] [--timeout-ms N] | async-generate [кількість]");
                return 1;
        }
    }

    private static async Task<int> RunImportAsync(string[] args, bool stream)
    {
        // розбір аргументів: шлях до файлу і необов'язковий --timeout-ms N
        string? path = null;
        var timeoutMs = 0;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--timeout-ms" && i + 1 < args.Length)
                int.TryParse(args[++i], out timeoutMs);
            else if (!args[i].StartsWith("async-", StringComparison.Ordinal) &&
                     !args[i].StartsWith("--", StringComparison.Ordinal))
                path = args[i];
        }
        path ??= Path.Combine("data", "sample.json");

        // ДОДАТКОВЕ 2: два джерела скасування (користувач і таймаут) зв'язуємо в один токен
        using var userCts = new CancellationTokenSource();
        using var timeoutCts = new CancellationTokenSource();
        if (timeoutMs > 0)
            timeoutCts.CancelAfter(timeoutMs);
            //Токен створюється в Cli. Він зв'язаний із двох джерел: Ctrl+C і таймаут. далі рядок 72
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(userCts.Token, timeoutCts.Token); 

        // Ctrl+C: не вбиваємо процес, а подаємо сигнал скасування
        ConsoleCancelEventHandler onCtrlC = (_, e) => { e.Cancel = true; userCts.Cancel(); };
        Console.CancelKeyPress += onCtrlC;

        var service = new LendingService(new InMemoryBookCopyStore());
        var events = 0;
        service.Changed += (_, _) => events++;            // лаб 6: подія для кожного доданого запису

        ConsoleProgress? progress = stream ? null : new ConsoleProgress();
        void Say(string text) { progress?.Done(); Console.WriteLine(text); }

        var importer = new JsonCatalogImporter();
        var sw = Stopwatch.StartNew();
        try
        {
            var added = stream
                ? await service.ImportStreamAsync(importer, path, linked.Token)
                : await service.ImportAsync(importer, path, linked.Token, progress); //токен передаю в ImportAsync сервіс
            Say($"Імпортовано записів: {added}");
            Console.WriteLine($"Подій Changed: {events}, час: {sw.ElapsedMilliseconds} мс");
            return 0;
        }
        // порядок catch важливий: скасування має стояти до загальних обробників
        catch (OperationCanceledException)
        {
            Say(timeoutCts.IsCancellationRequested
                ? $"Імпорт скасовано: перевищено таймаут {timeoutMs} мс."
                : "Імпорт скасовано.");
            return 2;
        }
        catch (DomainException ex)
        {
            Say($"Дані відхилено: {ex.Message}");
            return 3;
        }
        catch (JsonException ex)
        {
            Say($"Файл пошкоджено (некоректний JSON): {ex.Message}");
            return 4;
        }
        catch (FileNotFoundException)
        {
            Say($"Файл не знайдено: {path}");
            return 1;
        }
        catch (IOException ex)
        {
            Say($"Помилка читання файлу: {ex.Message}");
            return 5;
        }
        finally
        {
            Console.CancelKeyPress -= onCtrlC;   // відписка, як у лабі 6
        }
    }

    // Створює data/big.json (за замовчуванням 300 000 записів), щоб імпорт тривав достатньо довго
    private static async Task<int> GenerateAsync(string[] args)
    {
        var count = 300_000;
        foreach (var a in args)
            if (int.TryParse(a, out var n) && n > 0)
                count = n;

        var path = Path.Combine("data", "big.json");
        Directory.CreateDirectory("data");

        await using (var writer = new StreamWriter(path, append: false, new UTF8Encoding(false)))
        {
            await writer.WriteLineAsync("[");
            for (var i = 1; i <= count; i++)
            {
                var comma = i < count ? "," : "";
                await writer.WriteLineAsync(
                    $"  {{ \"id\": \"B-{i:D7}\", \"isbn\": \"978-000-{i:D7}\", \"title\": \"Книга {i}\", \"year\": {1800 + i % 220} }}{comma}");
            }
            await writer.WriteLineAsync("]");
        }

        Console.WriteLine($"Створено {path}: {count:N0} записів, {new FileInfo(path).Length / 1024 / 1024} МБ");
        return 0;
    }

    // ДОДАТКОВЕ 3: власний IProgress<int>. Стандартний Progress<T> у консолі викликає підписника з пулу потоків,
    // тому відсотки могли б з'явитися вже після підсумкового рядка; наш Report друкує одразу, в тому самому потоці.
    private sealed class ConsoleProgress : IProgress<int>
    {
        private bool _printed;

        public void Report(int percent)
        {
            Console.Write($"\r  Імпорт: {percent,3}%");
            _printed = true;
        }

        public void Done()
        {
            if (_printed)
            {
                Console.WriteLine();
                _printed = false;
            }
        }
    }
}