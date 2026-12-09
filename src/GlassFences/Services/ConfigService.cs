using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>
/// Loads and saves <see cref="AppConfig"/> as JSON. Writes are atomic (temp file + replace) and the previous
/// version is kept as <c>config.json.bak</c>, so a crash during a save never loses the layout.
/// </summary>
internal sealed class ConfigService
{
    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private readonly string _filePath;

    public ConfigService(string filePath)
    {
        _filePath = filePath;
    }

    public string FilePath => _filePath;

    private string BackupFilePath => _filePath + ".bak";

    /// <summary>
    /// Loads the configuration. Falls back to the backup, then to defaults, when the file is missing or corrupt.
    /// A corrupt file is renamed rather than overwritten so it can still be inspected.
    /// </summary>
    public AppConfig Load()
    {
        if (TryRead(_filePath, out var config))
        {
            return config;
        }

        if (File.Exists(_filePath))
        {
            PreserveCorruptFile();
        }

        return TryRead(BackupFilePath, out var backup) ? backup : new AppConfig();
    }

    /// <summary>Writes the configuration atomically.</summary>
    public void Save(AppConfig config)
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, Serialize(config));

        if (File.Exists(_filePath))
        {
            File.Replace(tempPath, _filePath, BackupFilePath, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tempPath, _filePath);
        }
    }

    /// <summary>Serializes a configuration with the same options as the persisted file.</summary>
    public static string Serialize(AppConfig config) => JsonSerializer.Serialize(config, SerializerOptions);

    /// <summary>Deserializes a configuration; returns null when the JSON is empty.</summary>
    public static AppConfig? Deserialize(string json) => JsonSerializer.Deserialize<AppConfig>(json, SerializerOptions);

    private static bool TryRead(string path, out AppConfig config)
    {
        config = new AppConfig();
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var loaded = Deserialize(File.ReadAllText(path));
            if (loaded is null)
            {
                return false;
            }

            Normalize(loaded);
            config = loaded;
            return true;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not read configuration '{path}': {exception.Message}");
            return false;
        }
    }

    /// <summary>Replaces null collections (possible with hand-edited files) by empty ones.</summary>
    private static void Normalize(AppConfig config)
    {
        config.Settings ??= new AppSettings();
        config.Fences ??= new List<FenceConfig>();
        config.Layouts ??= new Dictionary<string, ScreenLayout>();
        config.Fences.RemoveAll(fence => fence is null);
        foreach (var layout in config.Layouts.Values)
        {
            layout.FenceBounds ??= new Dictionary<Guid, PixelRect>();
        }
    }

    private void PreserveCorruptFile()
    {
        try
        {
            string corruptPath = $"{_filePath}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Move(_filePath, corruptPath);
        }
        catch (IOException exception)
        {
            Debug.WriteLine($"Could not preserve corrupt configuration: {exception.Message}");
        }
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
