using System.Text.Json;

namespace SysGlance.App;

internal sealed record WidgetPreferences(int? X = null, int? Y = null, bool AlwaysOnTop = true);

internal sealed class SettingsStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SysGlance");
    private static readonly string SettingsPath = Path.Combine(Folder, "settings.json");

    public WidgetPreferences Load()
    {
        try
        {
            using var stream = File.OpenRead(SettingsPath);
            if (stream.Length > 4096) return new();
            var settings = JsonSerializer.Deserialize<WidgetPreferences>(stream);
            if (settings is not null && settings.X.HasValue == settings.Y.HasValue &&
                IsCoordinate(settings.X) && IsCoordinate(settings.Y))
                return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    public void Save(WidgetPreferences preferences)
    {
        var temporary = Path.Combine(Folder, $"settings-{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(Folder);
            using (var stream = File.Open(temporary, FileMode.CreateNew))
                JsonSerializer.Serialize(stream, preferences);
            File.Move(temporary, SettingsPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static bool IsCoordinate(int? value) => value is null or (>= short.MinValue and <= short.MaxValue);
}
