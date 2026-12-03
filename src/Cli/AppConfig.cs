using Core.Configuration;
using Microsoft.Extensions.Configuration;

namespace Cli;

/// <summary>Єдине місце, де збирається конфігурація. Кожне пізніше джерело перекриває попереднє:
/// appsettings.json, appsettings.{Профіль}.json, user-secrets, змінні CROSSAPP_*,
/// проста змінна CROSSAPP_DATA_PATH, аргументи командного рядка.</summary>
public static class AppConfig
{
    private static IConfiguration? _configuration;
    private static AppOptions? _options;

    /// <summary>Профіль обирає змінна CROSSAPP_ENVIRONMENT, за замовчуванням Development.</summary>
    public static string ProfileName =>
        Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") is { Length: > 0 } p ? p : "Development";

    public static IConfiguration Configuration =>
        _configuration ??= Build(Environment.GetCommandLineArgs().Skip(1).ToArray());

    public static AppOptions Options =>
        _options ??= Configuration.Get<AppOptions>() ?? new AppOptions();

    public static IConfiguration Build(string[] args)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile($"appsettings.{ProfileName}.json", optional: true, reloadOnChange: false)
            .AddUserSecrets(typeof(AppConfig).Assembly, optional: true)
            .AddEnvironmentVariables(prefix: "CROSSAPP_");

        // проста змінна: CROSSAPP_DATA_PATH перекриває Storage:DataPath, але поступається аргументам
        var simplePath = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
        if (!string.IsNullOrWhiteSpace(simplePath))
            builder.AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:DataPath"] = simplePath });

        return builder.AddCommandLine(args).Build();
    }
}