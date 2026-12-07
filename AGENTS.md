# Repository guide

## Project map

- `src/SyxPrompt/Program.cs` starts Avalonia; `App.axaml` holds the theme, styles and line icons; `MainWindow.axaml(.cs)` is the only window and owns UI state, validation, pickers, drag and drop and responsive layout.
- `src/SyxPrompt/Launch.cs` is UI-free and contains every platform-specific decision: shell quoting, preview/copy text, the PowerShell and POSIX launch scripts, terminal selection per OS and executable lookup. Keep platform logic here so it stays testable.
- `src/SyxPrompt/Config.cs` loads and saves `config.json` through a source-generated `System.Text.Json` context.
- `tests/SyxPrompt.Tests/` holds xUnit v3 tests; `EndToEndTests.cs` is skipped unless `SYXPROMPT_E2E=1`.
- `scripts/package.sh` and `packaging/` produce the release archives in `dist/` (ignored). `assets/icon.png` and `assets/SyxPrompt.icns` were derived from `assets/icon.ico`; regenerate them together if the icon changes.

## Development and verification

- .NET 10 SDK (`global.json`, which also selects the Microsoft.Testing.Platform runner for `dotnet test`).
- `dotnet build`, `dotnet test`, `dotnet run --project src/SyxPrompt`.
- `scripts/package.sh <version> <rid...>` must keep working for `win-*`, `linux-*` on any host and `osx-*` on macOS; CI runs a packaging smoke test for `linux-x64` and `win-x64`.
- CI (`.github/workflows/ci.yml`) runs `dotnet test` on Ubuntu, Windows and macOS. `release.yml` runs on `v*` tags and creates a draft release.
- Release builds are trimmed: avoid reflection-based JSON or XAML features that need runtime type discovery, and check `dotnet publish -r linux-x64` stays free of IL trim warnings.

## Project constraints

- The launched command is a public contract: `claude <--system-prompt-file|--append-system-prompt-file> <file> --model <id> --dangerously-skip-permissions`, run in the chosen working folder, with the terminal left open afterwards.
- Settings stay compatible with files written by the original Windows WPF version: same property names, same `Mode` and `Terminal` values, portable `syxprompt.config.json` next to the executable.
- Never pass user paths through a shell without `Launch.PsQuote`/`Launch.ShQuote`; outer process arguments go through `ProcessStartInfo.ArgumentList`.
- Keep `InvariantGlobalization` on so Linux builds do not need ICU.
- Keep `<Version>` in `SyxPrompt.csproj`, `CHANGELOG.md` and release tags in step.

## Language and presentation

Use English for internal code, Markdown, and GitHub content. Use Brazilian Portuguese for user-facing copy and preserve explicit locale options. Keep the README clean and informative. Introduce the project and its audience, then describe a concrete workflow and the features that support it. Use a relevant emoji in the title and each section heading. Finish with a technical section covering the actual stack, entry points, setup or verification commands, and links to deeper guides. Use plain Markdown without banners, badges, or repeated navigation. Give readers enough depth to evaluate and maintain the project from the README itself: explain a representative case, boundaries between components, important data or platform constraints, and what the checks actually verify. Scale the detail to the project and verify names, examples, links, and commands against the source. Keep repository presentation self-contained: omit live product URLs and link to source files, tests, and in-repository references. Document concrete interfaces and failure behavior where the source supports them. Replace prompts with verified project facts.

Organize the root README into three level-two chapters: “🧭 Project handbook”, “📚 Field reference”, and “🛠️ Technical details”. Keep project-specific topics as emoji-led subsections. Make the field reference useful on its own with concrete inputs, expected results, alternative outcomes, and a reproducible acceptance case. In the technical chapter, identify the implementing paths, compatibility constraints, verification evidence and limits. Expand coverage as the product grows.
