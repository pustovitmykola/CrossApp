namespace Core.Configuration;

/// <summary>Налаштування застосунку. Клас лежить у Core, але нічого не знає про джерела
/// конфігурації (файли, змінні середовища): їх читає Cli і передає сюди готовий об'єкт.</summary>
public sealed class AppOptions
{
    public string EnvironmentName { get; set; } = "Development";
    public LoggingOptions Logging { get; set; } = new();
    public StorageOptions Storage { get; set; } = new();
    public LibraryOptions Library { get; set; } = new();
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; set; } = "Information";

    public bool IsDebug =>
        string.Equals(MinimumLevel, "Debug", StringComparison.OrdinalIgnoreCase);
}

public sealed class StorageOptions
{
    public string DataPath { get; set; } = "data";
    public string FileName { get; set; } = "catalog.json";
    public string BooksFileName { get; set; } = "books.json";

    /// <summary>Повний шлях до файлу даних. Відносний DataPath рахується від baseDirectory,
    /// абсолютний береться як є. Метод лише обчислює рядок і не створює каталогів.</summary>
    public string ResolveFullPath(string baseDirectory, string? fileName = null)
    {
        var name = string.IsNullOrWhiteSpace(fileName) ? FileName : fileName;
        var dir = Path.IsPathRooted(DataPath) ? DataPath : Path.Combine(baseDirectory, DataPath);
        return Path.GetFullPath(Path.Combine(dir, name));
    }
}

public sealed class LibraryOptions
{
    public int LoanDays { get; set; } = 14;
}