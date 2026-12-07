using Xunit;

namespace SyxPrompt.Tests;

public class ConfigTests
{
    static string TempFile() => Path.Combine(Directory.CreateTempSubdirectory().FullName, "config.json");

    [Fact]
    public void MissingFile_GivesDefaults()
    {
        var c = Config.Load(TempFile());
        Assert.Equal("claude-opus-5-5", c.Model);
        Assert.Equal("replace", c.Mode);
        Assert.Equal("auto", c.Terminal);
        Assert.Equal(4, c.Models.Count);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        string path = TempFile();
        var c = Config.Load(path);
        c.Model = "custom-model";
        c.Mode = "append";
        c.Recent.Add("/x/prompt.md");
        c.Save();

        var again = Config.Load(path);
        Assert.Equal("custom-model", again.Model);
        Assert.Equal("append", again.Mode);
        Assert.Equal(["/x/prompt.md"], again.Recent);
    }

    [Fact]
    public void ReadsHandEditedFilesFromTheWindowsVersion()
    {
        string path = TempFile();
        File.WriteAllText(path, """
            {
              // comments and trailing commas are fine
              "model": "claude-haiku-5-5",
              "Terminal": "wt",
              "Models": [ { "Name": "Mine", "Id": "my-model" }, { "Name": "Empty", "Id": "" }, ],
            }
            """);
        var c = Config.Load(path);
        Assert.Equal("claude-haiku-5-5", c.Model);
        Assert.Equal("wt", c.Terminal);
        Assert.Equal("my-model", Assert.Single(c.Models).Id);
    }

    [Fact]
    public void CorruptFile_IsBackedUpBeforeDefaultsReplaceIt()
    {
        string path = TempFile();
        File.WriteAllText(path, "{ not json");
        var c = Config.Load(path);
        Assert.Equal("claude-opus-5-5", c.Model);
        Assert.Equal("{ not json", File.ReadAllText(path + ".bak"));
    }
}
