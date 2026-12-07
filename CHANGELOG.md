# Changelog

All notable changes to SyxPrompt are listed here. Versions follow [Semantic Versioning](https://semver.org).

## [1.0.0] - 2026-12-07

First public release.

### Added

- Windows, macOS and Linux support. The interface moved from WPF (.NET Framework 4.8, Windows only) to Avalonia 12 on .NET 10.
- Terminal launch on macOS (Terminal.app or any app named in `Terminal`) and Linux (x-terminal-emulator, GNOME Terminal, Ptyxis, Konsole, Xfce Terminal, GNOME Console, kitty, Alacritty, WezTerm, foot, xterm).
- `⌘O` on macOS for browsing, and command previews in POSIX shell syntax on macOS and Linux.
- Release packaging: single-file self-contained executables for Windows and Linux, an ad-hoc signed `.app` for macOS, and a tag-driven GitHub workflow with checksums.
- Unit tests for command quoting, per-platform process arguments and settings, and an opt-in end-to-end launch test.

### Changed

- The window uses the native title bar and borders of each system instead of a custom borderless frame.
- Controls are keyboard-focusable with a visible focus state; Enter no longer overrides a focused button.
- Settings files accept comments and trailing commas, and property names are case-insensitive.

### Fixed

- A settings file that fails to parse is copied to `config.json.bak` instead of being silently overwritten with defaults.
- Portable mode works with single-file builds (the executable folder is read from `AppContext.BaseDirectory`).
- Process arguments are passed through `ArgumentList`, so folders with spaces or a trailing backslash reach Windows Terminal intact.
- Recent-file de-duplication is case-sensitive on Linux.
- On macOS and Linux, claude runs through the login shell, so installs that rely on shell startup files (nvm, Homebrew) are found.
- On Windows, `claude.ps1` is preferred over `claude.cmd`, so prompt paths containing `&` or `%` are not interpreted by `cmd.exe`.
