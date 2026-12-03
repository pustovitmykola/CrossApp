using Core.Abstractions;

namespace Core.Storage;

/// <summary>ДОДАТКОВЕ 3: централізований вибір і комбінування реалізацій за аргументами.</summary>
public static class StoreFactory
{
    /// <summary>Запасний шлях, якщо його не передано з конфігурації. Рахується від каталогу
    /// застосунку, а не від поточного каталогу, тому не залежить від способу запуску.</summary>
    public static string DefaultFilePath =>
        Path.Combine(AppContext.BaseDirectory, "data", "catalog.json");

    public static IBookCopyStore Create(string[] args, string? filePath = null)
    {
        bool useFile = args.Contains("--file");
        bool useCache = args.Contains("--cache");

        IBookCopyStore store = useFile
            ? new FileBookCopyStore(filePath ?? DefaultFilePath)
            : new InMemoryBookCopyStore(SampleData.Copies());

        if (useCache)
            store = new CachingBookCopyStore(store);

        return store;
    }
}