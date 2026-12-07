using System.Diagnostics;
using System.Text;

namespace SyxPrompt;

public enum Os { Windows, MacOS, Linux }

public sealed record LaunchRequest(string PromptFile, string Model, string WorkDir, bool Append);

/// <summary>Builds the Claude Code command line and the terminal process for each platform.</summary>
public static class Launch
{
    public static Os Current =>
        OperatingSystem.IsWindows() ? Os.Windows : OperatingSystem.IsMacOS() ? Os.MacOS : Os.Linux;

    public static string PsQuote(string s) => "'" + s.Replace("'", "''") + "'";
    public static string ShQuote(string s) => "'" + s.Replace("'", "'\\''") + "'";

    static Func<string, string> Quote(Os os) => os == Os.Windows ? PsQuote : ShQuote;

    /// <summary>Arguments passed to claude, quoted for the platform shell.</summary>
    public static string ClaudeArgs(LaunchRequest r, Os os)
    {
        var q = Quote(os);
        string flag = r.Append ? "--append-system-prompt-file" : "--system-prompt-file";
        return $"{flag} {q(r.PromptFile)} --model {q(r.Model)} --dangerously-skip-permissions";
    }

    /// <summary>The two lines a user would type: change directory, then run claude.</summary>
    public static string[] CommandLines(LaunchRequest r, Os os) => os == Os.Windows
        ? [$"Set-Location -LiteralPath {PsQuote(r.WorkDir)}", "claude " + ClaudeArgs(r, os)]
        : [$"cd {ShQuote(r.WorkDir)}", "claude " + ClaudeArgs(r, os)];

    public static string CopyText(LaunchRequest r, Os os) =>
        string.Join(os == Os.Windows ? "; " : " && ", CommandLines(r, os));

    static string Title(LaunchRequest r) => $"Claude · {r.Model} · {Path.GetFileName(r.PromptFile)}";

    public static string PowerShellScript(LaunchRequest r, string? claude) =>
        $"$Host.UI.RawUI.WindowTitle = {PsQuote(Title(r))}\n" +
        $"Set-Location -LiteralPath {PsQuote(r.WorkDir)}\n" +
        (claude != null ? "& " + PsQuote(claude) : "claude") + " " + ClaudeArgs(r, Os.Windows);

    /// <summary>
    /// POSIX script for macOS and Linux. claude runs in the user's login shell so PATH additions such as nvm
    /// or Homebrew apply, then an interactive shell stays open in the folder after claude exits.
    /// </summary>
    public static string ShellScript(LaunchRequest r, string? claude)
    {
        string run = $"cd {ShQuote(r.WorkDir)} && {(claude != null ? ShQuote(claude) : "claude")} {ClaudeArgs(r, Os.Linux)}";
        return $"printf '\\033]0;%s\\007' {ShQuote(Title(r))}\n" +
               $"cd {ShQuote(r.WorkDir)} && \"${{SHELL:-/bin/sh}}\" -lic {ShQuote(run)}\n" +
               "exec \"${SHELL:-/bin/sh}\"\n";
    }

    // Terminals and the arguments that make them run "program args..." on Linux.
    // x-terminal-emulator first: it is the terminal the user picked as the Debian/Ubuntu default.
    static readonly (string Name, string[] Prefix)[] LinuxTerminals =
    [
        ("x-terminal-emulator", ["-e"]), ("gnome-terminal", ["--"]), ("ptyxis", ["--"]), ("konsole", ["-e"]),
        ("xfce4-terminal", ["-x"]), ("kgx", ["--"]), ("kitty", []), ("alacritty", ["-e"]), ("wezterm", ["start", "--"]),
        ("foot", []),
        ("xterm", ["-e"]),
    ];

    /// <summary>Terminal process that runs the claude command. Returns null when no terminal is found.</summary>
    /// <param name="find">Resolves an executable name to a full path, or null.</param>
    /// <param name="macScript">macOS only: path of the .command file that holds <see cref="ShellScript"/>.</param>
    public static ProcessStartInfo? StartInfo(LaunchRequest r, string? claude, string terminal, Os os,
        Func<string, string?> find, string? macScript = null)
    {
        terminal = (terminal ?? "auto").Trim();
        switch (os)
        {
            case Os.Windows:
            {
                string shell = terminal.Equals("pwsh", StringComparison.OrdinalIgnoreCase) ? "pwsh.exe" : "powershell.exe";
                string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(PowerShellScript(r, claude)));
                string[] shellArgs = ["-NoExit", "-NoLogo", "-ExecutionPolicy", "Bypass", "-EncodedCommand", enc];
                bool tryWt = terminal.Equals("auto", StringComparison.OrdinalIgnoreCase) || terminal.Equals("wt", StringComparison.OrdinalIgnoreCase);
                string? wt = tryWt ? find("wt.exe") : null;
                return wt != null
                    ? Psi(wt, ["-d", r.WorkDir.Replace(";", "\\;"), shell, .. shellArgs]) // wt splits commands on ";"
                    : Psi(shell, shellArgs, r.WorkDir);
            }
            case Os.MacOS:
            {
                // "open" needs no Automation permission, unlike AppleScript. Any app that runs .command files works.
                string app = terminal.Equals("auto", StringComparison.OrdinalIgnoreCase) ? "Terminal" : terminal;
                return Psi("/usr/bin/open", ["-a", app, macScript ?? throw new ArgumentNullException(nameof(macScript))]);
            }
            default:
            {
                var known = LinuxTerminals.FirstOrDefault(t => t.Name == Path.GetFileName(terminal));
                var candidates = terminal.Equals("auto", StringComparison.OrdinalIgnoreCase)
                    ? LinuxTerminals
                    : [(terminal, known.Name != null ? known.Prefix : ["-e"]), .. LinuxTerminals];
                foreach (var (name, prefix) in candidates)
                {
                    string? exe = find(name);
                    if (exe != null) return Psi(exe, [.. prefix, "sh", "-c", ShellScript(r, claude)], r.WorkDir);
                }
                return null;
            }
        }
    }

    static ProcessStartInfo Psi(string file, IEnumerable<string> args, string? dir = null)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = false };
        if (dir != null) psi.WorkingDirectory = dir;
        foreach (var a in args) psi.ArgumentList.Add(a);
        return psi;
    }

    // ------------------------------------------------------------ executable lookup

    /// <summary>PATH plus the usual install locations GUI apps miss (macOS apps don't inherit the shell PATH).</summary>
    public static List<string> SearchDirs(Os os)
    {
        var dirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).ToList();
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        dirs.Add(Path.Combine(home, ".local", "bin"));
        dirs.Add(Path.Combine(home, ".claude", "local"));
        if (os == Os.Windows)
        {
            dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"));
            dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps"));
        }
        else
        {
            dirs.AddRange(["/opt/homebrew/bin", "/usr/local/bin", Path.Combine(home, ".npm-global", "bin")]);
        }
        return dirs;
    }

    public static string? Find(IEnumerable<string> dirs, params string[] names)
    {
        foreach (string d in dirs)
        {
            string dir = d.Trim().Trim('"');
            if (dir.Length == 0) continue;
            foreach (string name in names)
            {
                string p = Path.Combine(dir, name);
                if (File.Exists(p)) return p;
            }
        }
        return null;
    }

    // claude.ps1 before claude.cmd: cmd.exe would interpret & | ^ % in the prompt path.
    public static string? FindClaude(Os os) =>
        Find(SearchDirs(os), os == Os.Windows ? ["claude.exe", "claude.ps1", "claude.cmd"] : ["claude"]);

    /// <summary>Opens a terminal running claude. Returns an error message, or null on success.</summary>
    public static string? Start(LaunchRequest r, string? claude, string terminal)
    {
        Os os = Current;
        var dirs = SearchDirs(os);
        string? script = null;
        if (OperatingSystem.IsMacOS())
        {
            // The script deletes itself first; Terminal has already read it by then.
            script = Path.Combine(Path.GetTempPath(), $"syxprompt-{Guid.NewGuid():N}.command");
            File.WriteAllText(script, "#!/bin/sh\nrm -f \"$0\"\n" + ShellScript(r, claude));
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var psi = StartInfo(r, claude, terminal, os, name => Find(dirs, name), script);
        if (psi == null) return "Nenhum terminal encontrado. Defina \"Terminal\" no config.json.";

        using var p = Process.Start(psi);
        if (os == Os.MacOS && p != null && p.WaitForExit(5000) && p.ExitCode != 0)
        {
            File.Delete(script!);
            return $"Não foi possível abrir o app \"{terminal}\" (open saiu com código {p.ExitCode}).";
        }
        return null;
    }
}
