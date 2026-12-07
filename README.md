# ⚡ SyxPrompt

SyxPrompt is a small desktop launcher for people who keep their own Claude Code system prompts in files. Pick a prompt file, a model and a working folder, press Enter, and a new terminal opens running Claude Code with that prompt, that model and permission prompts bypassed. It runs on Windows, macOS and Linux, and its interface is in Brazilian Portuguese.

Every click ends in the same command you could type yourself:

```sh
cd '/home/me/projects/api'
claude --system-prompt-file '/home/me/prompts/reviewer.md' --model 'claude-opus-5-5' --dangerously-skip-permissions
```

## 🧭 Project handbook

### 👥 Who it is for

- **Claude Code users with several system prompts** (a reviewer, a tutor, a terse pair programmer) who switch between them and between models during the day.
- **The person at the keyboard** is the only actor. SyxPrompt talks to nothing on the network; it only reads the prompt file, writes its own settings file and starts a terminal. Claude Code itself must already be installed and signed in.

### 📥 Install

You need Claude Code installed and signed in first, with the `claude` command working in a terminal. Then download the archive for your system from the [latest release](../../releases/latest):

| System | File |
|---|---|
| Windows 10/11, Intel or AMD | `SyxPrompt-<version>-win-x64.zip` |
| Windows on Arm | `SyxPrompt-<version>-win-arm64.zip` |
| macOS, Apple Silicon (M1 and later) | `SyxPrompt-<version>-osx-arm64.zip` |
| macOS, Intel | `SyxPrompt-<version>-osx-x64.zip` |
| Linux, x86-64 | `SyxPrompt-<version>-linux-x64.tar.gz` |
| Linux, Arm64 | `SyxPrompt-<version>-linux-arm64.tar.gz` |

Nothing else is needed: each build carries its own .NET runtime. `SHA256SUMS.txt` in the release lists the checksums.

**Windows.** Extract the zip and run `SyxPrompt.exe`; put it anywhere you like (for example `%LOCALAPPDATA%\Programs\SyxPrompt`) and pin it to Start. The first run may show SmartScreen: *More info → Run anyway*.

**macOS.** Double-click the zip, drag `SyxPrompt.app` into Applications and open it. macOS blocks the first launch because the app is not notarized: open *System Settings → Privacy & Security* and click *Open Anyway*, or run once in Terminal:

```sh
xattr -dr com.apple.quarantine /Applications/SyxPrompt.app
```

**Linux.** Extract and run `SyxPrompt/SyxPrompt`. To get a menu entry with the icon:

```sh
mkdir -p ~/.local/opt ~/.local/share/applications ~/.local/share/icons/hicolor/256x256/apps
tar -xzf SyxPrompt-*-linux-x64.tar.gz -C ~/.local/opt
cp ~/.local/opt/SyxPrompt/syxprompt.png ~/.local/share/icons/hicolor/256x256/apps/
sed "s|^Exec=SyxPrompt|Exec=$HOME/.local/opt/SyxPrompt/SyxPrompt|" ~/.local/opt/SyxPrompt/syxprompt.desktop \
  > ~/.local/share/applications/syxprompt.desktop
```

To update, replace the app or folder with the new version; your settings live elsewhere (see [Settings file](#️-settings-file)) and are kept.

### 🧭 Launching a session

1. **Choose the prompt.** Drag a `.txt` or `.md` file onto the window, click the drop area, press `Ctrl+O` (`⌘O` on macOS) or click a recent-file chip. The card shows the file name, line count, size, folder and its first three non-empty lines.
2. **Choose the model.** Click a model card (Opus 5.5, Sonnet 5.5, Haiku 5.5, Fable 5.2) or type any model ID in the field below the cards. Typing an ID that matches a card highlights that card.
3. **Choose the mode.** *Substituir o padrão* replaces Claude Code's built-in system prompt; *Adicionar ao padrão* appends yours to it (see [Prompt modes](#-prompt-modes)).
4. **Choose the working folder.** Type a path or click *Escolher* to pick one. Claude Code starts in this folder.
5. **Check the command.** The *Comando* box always shows the exact `cd` and `claude` lines, quoted for your platform's shell. The copy button puts them on the clipboard as one line.
6. **Press Enter or click *Abrir Claude*.** SyxPrompt validates the inputs, opens a terminal, saves your choices and closes. When Claude Code exits, the terminal stays open in the working folder.

If something is wrong, nothing launches and a red message appears at the bottom of the window instead (for example *A pasta de trabalho não existe*).

### 🧩 Features

- **Recent files:** the last six prompt files that still exist appear as one-click chips (up to ten are remembered).
- **Editable model list:** the model cards come from the settings file, so you can rename, add or remove them.
- **Adapts to the screen:** the window never opens larger than the usable screen area, model cards drop to two columns in narrow windows, and short screens hide the hints and the prompt preview while the *Abrir Claude* button stays visible.
- **Command-line file argument:** `SyxPrompt /path/to/prompt.md` opens with that file selected. On Windows this also makes *Open with* and dropping a file onto `SyxPrompt.exe` work.
- **Keyboard:** every control is reachable with Tab and has a visible focus state; Enter launches from anywhere except a focused button (so Enter still activates buttons).
- **Remembers everything:** file, model, folder and mode are saved on each successful launch.

### 🖥️ Terminals per platform

| Platform | Default (`"Terminal": "auto"`) | Other values |
|---|---|---|
| Windows | Windows Terminal (`wt.exe`) running Windows PowerShell; plain PowerShell window when Windows Terminal is missing | `wt`, `powershell`, `pwsh` (PowerShell 7) |
| macOS | Terminal.app, through a temporary `.command` script opened with `open -a` | any app that runs `.command` files, by name, such as `iTerm` |
| Linux | first one found of `x-terminal-emulator` (the Debian/Ubuntu default), `gnome-terminal`, `ptyxis`, `konsole`, `xfce4-terminal`, `kgx`, `kitty`, `alacritty`, `wezterm`, `foot`, `xterm` | any of those names, or another executable (name or full path) that accepts `-e program args…` |

On macOS the `open` approach needs no Automation permission. The temporary script lives in the system temp folder and deletes itself as soon as the terminal starts it.

### ⚠️ About bypass permissions

`--dangerously-skip-permissions` is always on: Claude Code runs commands and edits files **without asking for confirmation**. Only point SyxPrompt at folders and machines you trust. The orange *Bypass permissions sempre ativo* badge is there as a reminder.

## 📚 Field reference

### 📋 Prompt modes

| Mode in the UI | Flag | Effect | Pick it when |
|---|---|---|---|
| Substituir o padrão (`replace`) | `--system-prompt-file` | Your file becomes the whole system prompt. Claude Code's built-in tool instructions are gone. | Your prompt is complete on its own. |
| Adicionar ao padrão (`append`) | `--append-system-prompt-file` | Claude Code keeps its default prompt and adds your file at the end. | You want to add a persona or rules on top of normal Claude Code behavior. |

### ⚙️ Settings file

| Platform | Location |
|---|---|
| Windows | `%APPDATA%\SyxPrompt\config.json` |
| macOS | `~/Library/Application Support/SyxPrompt/config.json` |
| Linux | `$XDG_CONFIG_HOME/SyxPrompt/config.json` (usually `~/.config/SyxPrompt/config.json`) |

**Portable mode:** if a file named `syxprompt.config.json` sits next to the executable, SyxPrompt uses it instead (handy on a USB stick with the Windows or Linux build).

```json
{
  "PromptFile": "/home/me/prompts/reviewer.md",
  "Model": "claude-opus-5-5",
  "WorkDir": "/home/me/projects",
  "Mode": "replace",
  "Terminal": "auto",
  "Recent": [],
  "Models": [
    { "Name": "Opus 5.5",   "Id": "claude-opus-5-5" },
    { "Name": "Sonnet 5.5", "Id": "claude-sonnet-5-5" },
    { "Name": "Haiku 5.5",  "Id": "claude-haiku-5-5" },
    { "Name": "Fable 5.2",  "Id": "claude-fable-5-2" }
  ]
}
```

| Field | Values | Default when missing or empty |
|---|---|---|
| `PromptFile` | absolute path | none (the drop area asks for a file) |
| `Model` | any model ID | `claude-opus-5-5` |
| `WorkDir` | absolute path | your home folder |
| `Mode` | `replace` or `append` | `replace` (any other value also means `replace`) |
| `Terminal` | see [Terminals per platform](#️-terminals-per-platform) | `auto` |
| `Recent` | list of paths, newest first | empty |
| `Models` | list of `{ "Name", "Id" }`; entries without `Id` are dropped | the four models above |

Property names are case-insensitive, and `//` comments and trailing commas are accepted, so hand-edited files from the original Windows-only version still load. If the file cannot be parsed, SyxPrompt copies it to `config.json.bak`, starts with defaults and only overwrites the original on the next launch.

### ⌨️ Shortcuts

| Key | Action |
|---|---|
| `Enter` | Open Claude (unless a button has focus) |
| `Ctrl+O` / `⌘O` | Browse for a prompt file |
| `Esc` | Close |

### 🧪 Acceptance case

**Start:** Claude Code installed at `~/.local/bin/claude`; a file `~/prompts/it's mine.md` with three lines; an existing folder `~/work`.

**Input:** open SyxPrompt, drop the file, click *Haiku 5.5*, select *Adicionar ao padrão*, set the folder to `~/work`, press Enter.

**Expected:**
- The *Comando* box shows, on macOS and Linux (paths expanded):
  ```sh
  cd '/home/me/work'
  claude --append-system-prompt-file '/home/me/prompts/it'\''s mine.md' --model 'claude-haiku-5-5' --dangerously-skip-permissions
  ```
  and on Windows the PowerShell form `Set-Location -LiteralPath 'C:\Users\me\work'` with `'it''s mine.md'`.
- A terminal opens in `~/work` with Claude Code running on Haiku with the prompt appended; the SyxPrompt window closes.
- The settings file now has `"Mode": "append"`, `"Model": "claude-haiku-5-5"` and the prompt path at the top of `Recent`.

**Alternative outcomes:**
- Folder typed as `~/does-not-exist` → nothing launches, the message *A pasta de trabalho não existe* appears.
- Model field emptied → *Escolha um modelo*.
- Prompt file deleted after selection → the card turns red with *Não encontrado: …* and Enter shows *Escolha um arquivo de system prompt*.
- Linux with none of the listed terminals → *Nenhum terminal encontrado. Defina "Terminal" no config.json.*

The automated version of this case is [`tests/SyxPrompt.Tests`](tests/SyxPrompt.Tests): unit tests cover the quoting and per-platform process arguments, and the opt-in end-to-end test opens a real terminal with a fake `claude`.

### 🩺 Troubleshooting

**Red banner *Claude Code não encontrado*.** SyxPrompt looks for `claude` (`claude.exe`, `claude.ps1` or `claude.cmd` on Windows, in that order) on `PATH` and in `~/.local/bin`, `~/.claude/local`, `%APPDATA%\npm` (Windows), and `/opt/homebrew/bin`, `/usr/local/bin`, `~/.npm-global/bin` (macOS and Linux). Apps opened from the macOS Finder or Dock do not inherit your shell's `PATH`, which is why those folders are checked directly. Launching still works without a match: the terminal runs plain `claude` and your shell resolves it.

**macOS says the app is damaged or from an unidentified developer.** Release builds are ad-hoc signed, not notarized. Move `SyxPrompt.app` to Applications, then either open *System Settings → Privacy & Security* and click *Open Anyway*, or run `xattr -dr com.apple.quarantine /Applications/SyxPrompt.app`.

**Windows SmartScreen blocks `SyxPrompt.exe`.** The executable is not code-signed. Click *More info → Run anyway*, or build it yourself from source.

**Clicking *Abrir Claude* on macOS shows *Não foi possível abrir o app …*.** The `Terminal` setting names an app that `open -a` cannot find. Set it to `auto` or to the exact app name.

**Linux: *Procurar* or *Escolher* shows *Erro ao abrir seletor*.** File dialogs need the desktop's xdg-desktop-portal or GTK. Without them, drag the file onto the window and type the folder path.

## 🛠️ Technical details

### 🏗️ Component boundaries

SyxPrompt is a .NET 10 app with an Avalonia 12 interface. Everything is in one process with three parts:

- **Window** ([`MainWindow.axaml`](src/SyxPrompt/MainWindow.axaml), [`MainWindow.axaml.cs`](src/SyxPrompt/MainWindow.axaml.cs)) owns the UI state: the selected file, input validation, file and folder pickers, drag and drop, clipboard and responsive layout. Styles and the line icons are in [`App.axaml`](src/SyxPrompt/App.axaml).
- **Settings** ([`Config.cs`](src/SyxPrompt/Config.cs)) loads and saves the JSON file with a source-generated `System.Text.Json` context (trim-safe) and fills defaults. It is written only after a terminal started successfully.
- **Launch** ([`Launch.cs`](src/SyxPrompt/Launch.cs)) is UI-free and holds every platform decision: shell quoting (`PsQuote`, `ShQuote`), the preview and copy text, the PowerShell and POSIX scripts, the terminal process for each OS (`StartInfo`) and the executable search (`SearchDirs`, `Find`). All process arguments go through `ProcessStartInfo.ArgumentList`; only the inner script is quoted by hand.

Per platform, `Launch.Start` does:

- **Windows:** builds a PowerShell script (`Set-Location -LiteralPath …; & 'claude' …`), passes it Base64-encoded with `-EncodedCommand` and `-NoExit`, inside `wt.exe -d <folder>` or directly in `powershell.exe`/`pwsh.exe`.
- **macOS:** writes `$TMPDIR/syxprompt-<guid>.command` (mode `0700`) containing the POSIX script and runs `/usr/bin/open -a Terminal <file>`; if `open` exits non-zero within five seconds the error is shown and the file deleted.
- **Linux:** runs `<terminal> <exec flag> sh -c '<script>'`.

On macOS and Linux the script sets the window title, runs `cd <folder> && claude …` through `"$SHELL" -lic` so your login and shell startup files apply (nvm, Homebrew and similar PATH changes), then `exec "$SHELL"` so the terminal stays usable in the folder. On Windows, `claude.ps1` is preferred over `claude.cmd` because `cmd.exe` would interpret `&`, `|`, `^` and `%` in a prompt path.

### 🗺️ Repository map

| Path | What it answers |
|---|---|
| [`src/SyxPrompt/`](src/SyxPrompt) | The app: entry point [`Program.cs`](src/SyxPrompt/Program.cs), window, settings and launch logic |
| [`tests/SyxPrompt.Tests/`](tests/SyxPrompt.Tests) | xUnit tests for quoting, per-OS process arguments, executable lookup and settings, plus the opt-in end-to-end test |
| [`scripts/package.sh`](scripts/package.sh) | Builds the release archives into `dist/` |
| [`packaging/`](packaging) | macOS `Info.plist` template and the Linux `.desktop` entry |
| [`assets/`](assets) | `icon.ico` (Windows and window icon), `icon.png` (Linux), `SyxPrompt.icns` (macOS); the PNG and ICNS were derived from the ICO |
| [`.github/workflows/`](.github/workflows) | CI (tests on Ubuntu, Windows and macOS, plus a packaging smoke run) and tag-driven releases |
| [`CHANGELOG.md`](CHANGELOG.md) | What changed in each version |

### 🧰 Build and verification

Prerequisite: the .NET 10 SDK (pinned loosely in [`global.json`](global.json)). Nothing else is required; NuGet restores Avalonia.

```sh
dotnet run --project src/SyxPrompt                 # run from source
dotnet run --project src/SyxPrompt -- prompt.md    # with a file preselected
dotnet test                                        # unit tests
SYXPROMPT_E2E=1 dotnet test                        # also opens a real terminal (desktop session needed)
```

What the checks verify:

- **Unit tests** assert the exact `claude` arguments and the copy text per platform, run `ShQuote` output through `/bin/sh` with quotes, `$`, backticks, `;` and newlines, decode the Windows `-EncodedCommand` payload, check Windows Terminal and Linux terminal selection with fake lookups, run the POSIX launch script against a fake `claude` and check the folder and arguments it received, and cover settings defaults, round-trips, case-insensitive and commented files, and the corrupt-file backup.
- **End-to-end test** calls `Launch.Start` with a fake `claude` and waits for it to write a marker file from inside the new terminal. It has passed on macOS with Terminal.app.
- **Release 1.0.0 smoke checks:** the macOS arm64 `.app` was opened and inspected; the Linux arm64 build was run in a Debian 13 container under Xvfb, where pressing Enter opened xterm, ran a fake `claude` through `bash -lic` in a folder with a space, passed the expected arguments and saved the settings. The Windows builds and the macOS Intel build were produced and signed but not run.
- **Not automated:** the window itself (layout, drag and drop, pickers, clipboard). Check those by hand on each platform before a release.

### 📦 Releases

```sh
scripts/package.sh 1.0.0                     # macOS host: osx-arm64, osx-x64
scripts/package.sh 1.0.0 linux-x64 win-x64   # explicit runtime IDs
```

| Archive | Contents |
|---|---|
| `SyxPrompt-<version>-win-x64.zip`, `win-arm64.zip` | `SyxPrompt.exe` (single self-contained file) and `LICENSE.txt` |
| `SyxPrompt-<version>-linux-x64.tar.gz`, `linux-arm64.tar.gz` | `SyxPrompt/` with the single-file executable, `syxprompt.desktop`, `syxprompt.png` and `LICENSE` |
| `SyxPrompt-<version>-osx-arm64.zip`, `osx-x64.zip` | `SyxPrompt.app`, ad-hoc signed |

Builds are self-contained and trimmed, so users install no .NET runtime; each archive is roughly 15 to 19 MB. Globalization runs in invariant mode so Linux needs no ICU library. Windows and Linux archives can be built on any OS; the macOS bundle needs a Mac for `codesign` and `ditto`.

Pushing a tag such as `v1.0.0` runs [`release.yml`](.github/workflows/release.yml): tests, all six archives, a `SHA256SUMS.txt`, and a **draft** GitHub release to review and publish by hand. Bump `<Version>` in [`SyxPrompt.csproj`](src/SyxPrompt/SyxPrompt.csproj) and the changelog together with the tag.

Supported systems follow .NET 10: Windows 10 and 11 (x64, Arm64), macOS 15 or later (Apple Silicon and Intel), and current Linux distributions such as Ubuntu 22.04+, Debian 13 and Fedora 43+ (x64, Arm64) with an X11 or XWayland session.

Known limits: binaries are not notarized (macOS) or Authenticode-signed (Windows); on macOS, dropping a file on the Dock icon or using *Open With* does not select it (only the command-line argument does).

### 📄 License

[MIT](LICENSE)
