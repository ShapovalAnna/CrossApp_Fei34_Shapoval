using System.Text.Encodings.Web;
using System.Text.Json;

namespace Core.Storage;

// ЛАБ 9: спільні правила читання й запису JSON для всіх файлів даних.
public static class JsonFile
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,                                  // файл читабельний для людини
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,     // Id -> "id", IsIssued -> "isIssued"
        PropertyNameCaseInsensitive = true,                    // читаємо і старий формат з "Id" (лаба 5)
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping  // кирилиця лишається літерами, а не \u0426
    };

    // Атомарний запис: пишемо у .tmp, потім переміщуємо на місце старого файлу.
    // Якщо програма впаде посеред запису, постраждає лише .tmp, а основний файл лишиться цілим.
    public static void WriteAtomic<T>(string path, T value)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);   // теку data створюємо кодом
        var tmp = full + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, full, overwrite: true);
    }

    // Зіпсований JSON стає зрозумілим повідомленням (InvalidDataException), а не стектрейсом JsonException.
    public static T? Read<T>(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                $"Файл {Path.GetFileName(path)} пошкоджено (некоректний JSON): {ex.Message}", ex);
        }
    }
}