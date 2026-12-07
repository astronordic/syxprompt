using Xunit;

namespace SyxPrompt.Tests;

/// <summary>
/// Opens a real terminal window running a fake claude. Opt-in because it needs a desktop session:
/// SYXPROMPT_E2E=1 dotnet test. The terminal window stays open afterwards; close it by hand.
/// </summary>
public class EndToEndTests
{
    [Fact]
    public async Task Start_RunsClaudeInANewTerminal()
    {
        if (Environment.GetEnvironmentVariable("SYXPROMPT_E2E") != "1") { Assert.Skip("set SYXPROMPT_E2E=1"); return; }

        string dir = Directory.CreateTempSubdirectory("syxprompt-e2e").FullName;
        string marker = Path.Combine(dir, "ran.txt");
        string fake;
        if (OperatingSystem.IsWindows())
        {
            fake = Path.Combine(dir, "claude.cmd");
            File.WriteAllText(fake, $"@echo %* > \"{marker}\"\r\n");
        }
        else
        {
            fake = Path.Combine(dir, "claude");
            File.WriteAllText(fake, $"#!/bin/sh\necho \"$@\" > '{marker}'\n");
            File.SetUnixFileMode(fake, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        string prompt = Path.Combine(dir, "prompt.md");
        File.WriteAllText(prompt, "test");

        Assert.Null(Launch.Start(new LaunchRequest(prompt, "claude-haiku-5-5", dir, Append: true), fake, "auto"));

        for (int i = 0; i < 60 && !File.Exists(marker); i++) await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Contains("--append-system-prompt-file", File.ReadAllText(marker));
        Assert.Contains("claude-haiku-5-5", File.ReadAllText(marker));
    }
}
