using System.Text.Json;

namespace SIMS.UiTests;

public sealed class UiTestConfiguration
{
    public string BaseUrl { get; init; } = "http://localhost:5133";
    public Credentials Admin { get; init; } = new("admin@sims.com", "Admin@123");
    public Credentials Student { get; init; } = new("student@sims.com", "Student@123");

    public static UiTestConfiguration Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path)) return new UiTestConfiguration();

        var configuration = JsonSerializer.Deserialize<UiTestConfiguration>(
            File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return configuration ?? new UiTestConfiguration();
    }
}

public sealed record Credentials(string Email, string Password);
