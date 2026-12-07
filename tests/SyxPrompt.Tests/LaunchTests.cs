using System.Diagnostics;
using System.Text;
using Xunit;

namespace SyxPrompt.Tests;

public class LaunchTests
{
    static readonly LaunchRequest Req = new("/tmp/it's a prompt.md", "claude-opus-5-5", "/tmp/my dir", Append: false);

    [Fact]
    public void ClaudeArgs_UsesModeFlagAndQuotesValues()
    {
        Assert.Equal("--system-prompt-file '/tmp/it'\\''s a prompt.md' --model 'claude-opus-5-5' --dangerously-skip-permissions",
            Launch.ClaudeArgs(Req, Os.Linux));
        Assert.StartsWith("--append-system-prompt-file 'C:\\it''s.md'",
            Launch.ClaudeArgs(Req with { PromptFile = "C:\\it's.md", Append = true }, Os.Windows));
    }

    [Fact]
    public void CopyText_UsesThePlatformShellSyntax()
    {
        Assert.StartsWith("Set-Location -LiteralPath '/tmp/my dir'; claude ", Launch.CopyText(Req, Os.Windows));
        Assert.StartsWith("cd '/tmp/my dir' && claude ", Launch.CopyText(Req, Os.MacOS));
    }

    [Fact]
    public void ShQuote_SurvivesARealShell()
    {
        if (OperatingSystem.IsWindows()) Assert.Skip("needs /bin/sh");
        string tricky = "a b'c\"d$e`f\\g;h&&i\n";
        var psi = new ProcessStartInfo("/bin/sh", ["-c", "printf %s " + Launch.ShQuote(tricky)]) { RedirectStandardOutput = true };
        using var p = Process.Start(psi)!;
        Assert.Equal(tricky, p.StandardOutput.ReadToEnd());
    }

    [Fact]
    public void Windows_PrefersWindowsTerminalAndEncodesTheScript()
    {
        var psi = Launch.StartInfo(Req, @"C:\bin\claude.exe", "auto", Os.Windows, n => n == "wt.exe" ? @"C:\wt.exe" : null)!;
        Assert.Equal(@"C:\wt.exe", psi.FileName);
        Assert.Equal(["-d", "/tmp/my dir", "powershell.exe", "-NoExit"], psi.ArgumentList.Take(4));
        string script = Encoding.Unicode.GetString(Convert.FromBase64String(psi.ArgumentList[^1]));
        Assert.Contains("& 'C:\\bin\\claude.exe' --system-prompt-file '/tmp/it''s a prompt.md'", script);

        var semi = Launch.StartInfo(Req with { WorkDir = @"C:\a;b" }, null, "wt", Os.Windows, _ => @"C:\wt.exe")!;
        Assert.Equal(@"C:\a\;b", semi.ArgumentList[1]);

        var noWt = Launch.StartInfo(Req, null, "pwsh", Os.Windows, _ => @"C:\wt.exe")!;
        Assert.Equal("pwsh.exe", noWt.FileName);
        Assert.Equal("/tmp/my dir", noWt.WorkingDirectory);
    }

    [Fact]
    public void Linux_PicksTheFirstInstalledTerminalWithItsExecFlag()
    {
        var psi = Launch.StartInfo(Req, "/usr/bin/claude", "auto", Os.Linux, n => n == "konsole" ? "/usr/bin/konsole" : null)!;
        Assert.Equal("/usr/bin/konsole", psi.FileName);
        Assert.Equal(["-e", "sh", "-c"], psi.ArgumentList.Take(3));

        var custom = Launch.StartInfo(Req, null, "kitty", Os.Linux, n => n is "kitty" or "xterm" ? "/usr/bin/" + n : null)!;
        Assert.Equal(["sh", "-c"], custom.ArgumentList.Take(2));

        var byPath = Launch.StartInfo(Req, null, "/opt/gnome-terminal", Os.Linux, n => n.StartsWith('/') ? n : null)!;
        Assert.Equal(["--", "sh", "-c"], byPath.ArgumentList.Take(3));

        Assert.Null(Launch.StartInfo(Req, null, "auto", Os.Linux, _ => null));
    }

    [Fact]
    public void MacOS_OpensTheCommandFileInTheChosenApp()
    {
        var psi = Launch.StartInfo(Req, null, "iTerm", Os.MacOS, _ => null, "/tmp/x.command")!;
        Assert.Equal("/usr/bin/open", psi.FileName);
        Assert.Equal(["-a", "iTerm", "/tmp/x.command"], psi.ArgumentList);
    }

    [Fact]
    public void ShellScript_RunsClaudeInTheFolderWithTheArguments()
    {
        if (OperatingSystem.IsWindows()) { Assert.Skip("needs /bin/sh"); return; }
        string dir = Directory.CreateTempSubdirectory("syx test '").FullName;
        string fake = Path.Combine(dir, "claude");
        File.WriteAllText(fake, "#!/bin/sh\npwd > \"$(dirname \"$0\")/out\"\nfor a in \"$@\"; do echo \"$a\" >> \"$(dirname \"$0\")/out\"; done\n");
        File.SetUnixFileMode(fake, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var req = Req with { WorkDir = dir };
        var psi = new ProcessStartInfo("/bin/sh", ["-c", Launch.ShellScript(req, fake)])
        {
            RedirectStandardInput = true, // closed below, so the trailing interactive shell exits at once
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment = { ["SHELL"] = "/bin/sh" },
        };
        using (var p = Process.Start(psi)!)
        {
            p.StandardInput.Close();
            Assert.True(p.WaitForExit(10_000));
        }

        string[] lines = File.ReadAllLines(Path.Combine(dir, "out"));
        Assert.EndsWith(Path.GetFileName(dir), lines[0]); // pwd may resolve symlinks such as macOS /tmp -> /private/tmp
        Assert.Equal(["--system-prompt-file", req.PromptFile, "--model", "claude-opus-5-5", "--dangerously-skip-permissions"], lines[1..]);
    }

    [Fact]
    public void Find_ReturnsTheFirstMatchInOrder()
    {
        string a = Directory.CreateTempSubdirectory().FullName, b = Directory.CreateTempSubdirectory().FullName;
        File.WriteAllText(Path.Combine(b, "claude.cmd"), "");
        Assert.Equal(Path.Combine(b, "claude.cmd"), Launch.Find(["", " " + a + " ", "\"" + b + "\""], "claude.exe", "claude.cmd"));
        Assert.Null(Launch.Find([a], "claude"));
    }
}
