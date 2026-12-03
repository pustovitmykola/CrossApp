using Core.Domain;
using Core.Dto;
using Core.Storage;

namespace Cli;

/// <summary>Лаб.9. Команди: --config (ефективні налаштування), --export (колекція у JSON), --load (імпорт назад).</summary>
public static class ConfigDemo
{
    private static string BaseDir => AppContext.BaseDirectory;

    public static void ShowConfig()
    {
        var o = AppConfig.Options;
        Console.WriteLine($"Профіль      : {AppConfig.ProfileName} (EnvironmentName: {o.EnvironmentName})");
        Console.WriteLine($"Рівень логу  : {o.Logging.MinimumLevel}");
        Console.WriteLine($"Файл даних   : {o.Storage.ResolveFullPath(BaseDir)}");
        Console.WriteLine($"Файл видань  : {o.Storage.ResolveFullPath(BaseDir, o.Storage.BooksFileName)}");
        Console.WriteLine($"Строк видачі : {o.Library.LoanDays} дн.");

        // секрет ніколи не друкуємо: лише факт наявності й довжина
        var key = AppConfig.Configuration["Integration:ApiKey"];
        Console.WriteLine(string.IsNullOrEmpty(key)
            ? "ApiKey       : не задано"
            : $"ApiKey       : присутній, довжина {key.Length}");
    }

    public static int Export()
    {
        var o = AppConfig.Options;
        var copiesPath = o.Storage.ResolveFullPath(BaseDir);
        var booksPath = o.Storage.ResolveFullPath(BaseDir, o.Storage.BooksFileName);
        var set = SampleData.Report();

        try
        {
            Console.WriteLine($"Файл даних   : {copiesPath}");
            Console.WriteLine($"Файл видань  : {booksPath}");

            var books = set.Books.Select(b => b.ToDto()).ToList();
            var copies = set.Copies.Select(c => c.ToDto()).ToList();

            if (o.Logging.IsDebug)
                Console.WriteLine($"[debug] Записую {books.Count} видань у тимчасовий файл {JsonFile.TempPath(booksPath)}, потім підміна");

            JsonFile.Write(booksPath, books);
            Console.WriteLine($"Експортовано видань: {books.Count} -> {Path.GetFileName(booksPath)}");
            JsonFile.Write(copiesPath, copies);
            Console.WriteLine($"Експортовано примірників: {copies.Count} -> {Path.GetFileName(copiesPath)}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Технічна помилка ({ex.GetType().Name}): {ex.Message}");
            return 5;
        }
    }

    public static int Load()
    {
        var o = AppConfig.Options;
        var copiesPath = o.Storage.ResolveFullPath(BaseDir);
        var booksPath = o.Storage.ResolveFullPath(BaseDir, o.Storage.BooksFileName);

        try
        {
            if (!File.Exists(booksPath) || !File.Exists(copiesPath))
            {
                Console.WriteLine("Файлів даних ще немає: спершу виконай --export");
                return 5;
            }

            var books = JsonFile.Read<List<BookDto>>(booksPath) ?? new();
            var copies = JsonFile.Read<List<BookCopyDto>>(copiesPath) ?? new();

            // кожен запис проходить ті самі перевірки, що й при створенні
            for (int i = 0; i < books.Count; i++)
            {
                try { Book.FromDto(books[i]); }
                catch (Exception ex) when (ex is ArgumentException or NullReferenceException)
                { throw new DomainException($"Видання, запис {i + 1}: {ex.Message}", ex); }
            }
            for (int i = 0; i < copies.Count; i++)
            {
                try { BookCopy.FromDto(copies[i]); }
                catch (Exception ex) when (ex is ArgumentException or NullReferenceException)
                { throw new DomainException($"Примірник, запис {i + 1}: {ex.Message}", ex); }
            }

            Console.WriteLine($"Завантажено видань: {books.Count}, примірників: {copies.Count}");
            foreach (var b in books.Take(3))
                Console.WriteLine($" {b.Id} [{b.Isbn}] {b.Title} ({b.Year}) — {b.Author}");
            return 0;
        }
        catch (DomainException ex)
        {
            Console.WriteLine(ex.Message);
            return 4;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Технічна помилка ({ex.GetType().Name}): {ex.Message}");
            return 5;
        }
    }
}