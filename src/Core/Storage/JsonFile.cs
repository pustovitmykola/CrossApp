using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Domain;

namespace Core.Storage;

/// <summary>Читання й запис JSON в одному місці: однаковий формат для сховища, експорту та імпорту.
/// Запис атомарний: спочатку тимчасовий файл .tmp, потім File.Move підміняє справжній файл.</summary>
public static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,                      // старі файли з PascalCase теж читаються
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping    // кирилиця літерами, а не \uXXXX
    };

    public static string TempPath(string path) => path + ".tmp";

    public static void Write<T>(string path, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var tmp = TempPath(path);
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options), new UTF8Encoding(false));
            File.Move(tmp, path, overwrite: true);   // підміна однією операцією: файл або старий, або новий
        }
        catch
        {
            if (File.Exists(tmp)) File.Delete(tmp);
            throw;
        }
    }

    public static T? Read<T>(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var json = File.ReadAllText(path, Encoding.UTF8);
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new DomainException($"Файл пошкоджено (некоректний JSON): {ex.Message}", ex);
        }
    }
}