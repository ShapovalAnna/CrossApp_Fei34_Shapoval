namespace Core.Configuration;

// ЛАБ 9: типізовані налаштування. config.Get<AppOptions>() розкладає ключі на ці класи.
// Імена властивостей збігаються з ключами: Storage:DataPath -> Storage.DataPath.
public sealed class AppOptions
{
    public StorageOptions Storage { get; init; } = new();
    public LoggingOptions Logging { get; init; } = new();
    public LibraryOptions Library { get; init; } = new();
    public string EnvironmentName { get; init; } = "Development";
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; init; } = "Information";
}

public sealed class LibraryOptions
{
    public int LoanDays { get; init; } = 14;      // термін видачі, днів (ключ варіанта «Бібліотека»)
}

public sealed class StorageOptions
{
    public string DataPath { get; init; } = "data";
    public string FileName { get; init; } = "catalog.json";

    // Відносний DataPath рахуємо від baseDir (а не від поточної теки процесу), абсолютний лишаємо як є.
    // Path.Combine сам підставляє правильний роздільник: \ у Windows, / у Linux і macOS.
    public string ResolveFullPath(string baseDir)
    {
        var root = Path.IsPathRooted(DataPath) ? DataPath : Path.Combine(baseDir, DataPath);
        return Path.GetFullPath(Path.Combine(root, FileName));
    }
}