using System.Diagnostics;

namespace CoworkHub.UiTests;

/// <summary>
/// Запускає зібраний застосунок CoworkHub.Web у середовищі Testing (фіксований час 15.03.2027 09:00,
/// окрема база SQLite, службовий ендпоінт /__test/reset) один раз на весь прогін UI-тестів.
/// Якщо задано змінну BASE_URL, тести працюють з уже запущеним застосунком.
/// </summary>
public sealed class AppServerFixture : IAsyncLifetime
{
    private Process? _process;
    public string BaseUrl { get; private set; } = "http://127.0.0.1:5199";
    public HttpClient Http { get; } = new();

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("BASE_URL");
        if (!string.IsNullOrEmpty(external))
        {
            BaseUrl = external.TrimEnd('/');
            return;
        }

        var root = FindSolutionRoot();
        var webDir = Path.Combine(root, "src", "CoworkHub.Web");
        var dll = Path.Combine(webDir, "bin", "Debug", "net10.0", "CoworkHub.Web.dll");
        var dbPath = Path.Combine(Path.GetTempPath(), "coworkhub-uitests.db");

        var psi = new ProcessStartInfo("dotnet", $"\"{dll}\"")
        {
            WorkingDirectory = webDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        psi.Environment["ASPNETCORE_URLS"] = BaseUrl;
        psi.Environment["ConnectionStrings__Default"] = $"Data Source={dbPath}";
        _process = Process.Start(psi) ?? throw new InvalidOperationException("Не вдалося запустити застосунок");
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var response = await Http.GetAsync(BaseUrl + "/");
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException)
            {
                // сервер ще стартує
            }
            await Task.Delay(250);
        }
        throw new TimeoutException($"Застосунок не відповів на {BaseUrl} за 60 с");
    }

    /// <summary>Повертає базу до початкових даних, щоб кожен тест був незалежним.</summary>
    public async Task ResetDatabaseAsync()
    {
        var response = await Http.PostAsync(BaseUrl + "/__test/reset", null);
        response.EnsureSuccessStatusCode();
    }

    public Task DisposeAsync()
    {
        if (_process is { HasExited: false })
        {
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit(5000);
        }
        _process?.Dispose();
        Http.Dispose();
        return Task.CompletedTask;
    }

    public static string FindSolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CoworkHub.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Не знайдено CoworkHub.slnx");
    }
}

[CollectionDefinition("ui")]
public class UiCollection : ICollectionFixture<AppServerFixture> { }
