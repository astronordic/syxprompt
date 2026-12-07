using System.Text.Json;
using System.Text.Json.Serialization;

namespace SyxPrompt;

public class ModelInfo
{
    public string Name { get; set; } = "";
    public string Id { get; set; } = "";
}

public class Config
{
    public string PromptFile { get; set; } = "";
    public string Model { get; set; } = "";
    public string WorkDir { get; set; } = "";
    public string Mode { get; set; } = "";      // "replace" | "append"
    public string Terminal { get; set; } = "";  // "auto" or a platform-specific terminal, see README
    public List<string> Recent { get; set; } = [];
    public List<ModelInfo> Models { get; set; } = [];

    [JsonIgnore] public string FilePath { get; set; } = "";

    /// <summary>Portable config next to the executable wins over the per-user one.</summary>
    public static string DefaultPath()
    {
        string portable = Path.Combine(AppContext.BaseDirectory, "syxprompt.config.json");
        return File.Exists(portable)
            ? portable
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SyxPrompt", "config.json");
    }

    public static Config Load() => Load(DefaultPath());

    public static Config Load(string path)
    {
        Config? c = null;
        if (File.Exists(path))
        {
            try { c = JsonSerializer.Deserialize(File.ReadAllText(path), ConfigJson.Default.Config); }
            catch (Exception)
            {
                // Keep the user's broken file instead of overwriting it with defaults on the next save.
                try { File.Copy(path, path + ".bak", true); } catch (IOException) { }
            }
        }
        c ??= new Config();
        c.FilePath = path;

        c.PromptFile ??= "";
        if (string.IsNullOrWhiteSpace(c.Model)) c.Model = "claude-opus-5-5";
        if (string.IsNullOrWhiteSpace(c.WorkDir)) c.WorkDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (c.Mode != "append") c.Mode = "replace";
        if (string.IsNullOrWhiteSpace(c.Terminal)) c.Terminal = "auto";
        c.Recent = (c.Recent ?? []).Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
        c.Models = (c.Models ?? []).Where(m => m != null && !string.IsNullOrWhiteSpace(m.Id)).ToList();
        if (c.Models.Count == 0)
        {
            c.Models =
            [
                new() { Name = "Opus 5.5", Id = "claude-opus-5-5" },
                new() { Name = "Sonnet 5.5", Id = "claude-sonnet-5-5" },
                new() { Name = "Haiku 5.5", Id = "claude-haiku-5-5" },
                new() { Name = "Fable 5.2", Id = "claude-fable-5-2" },
            ];
        }
        return c;
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, ConfigJson.Default.Config));
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(Config))]
internal partial class ConfigJson : JsonSerializerContext;
