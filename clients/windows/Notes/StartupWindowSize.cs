using System.Text.Json;

namespace Notes;

internal readonly record struct StartupWindowSize(int Width, int Height)
{
    private const string FileName = "startup-window-size.json";
    private static readonly StartupWindowSize Default = new(1120, 720);

    internal bool IsValid => Width > 0 && Height > 0;

    internal static StartupWindowSize Load()
    {
        try
        {
            var path = Path.Combine(App.GetDataDirectory(), FileName);
            if (!File.Exists(path)) return Default;
            var size = JsonSerializer.Deserialize(File.ReadAllText(path), SettingsJson.Default.StartupWindowSize);
            return size.IsValid ? size : Default;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return Default;
        }
    }

    internal void Save()
    {
        var directory = App.GetDataDirectory();
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, FileName);
        var temporaryPath = Path.Combine(directory, $"{FileName}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this, SettingsJson.Default.StartupWindowSize));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
