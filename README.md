<div align="center">

<img src="docs/screenshots/icon.png" width="96" alt="DSK JSON Editor icon">

# DSK JSON Editor

**A fast, portable JSON viewer and editor for Windows.** One small `.exe`, no installer, no dependencies.

[![Build](https://github.com/dskmusic/dsk-json-editor/actions/workflows/build.yml/badge.svg)](https://github.com/dskmusic/dsk-json-editor/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/dskmusic/dsk-json-editor)](https://github.com/dskmusic/dsk-json-editor/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078d4)

**English** · [Español](README.es.md)

<img src="docs/screenshots/main-dark.png" alt="DSK JSON Editor — dark theme">

</div>

## Download

Get **`DSKJsonEditor.exe`** from the [latest release](https://github.com/dskmusic/dsk-json-editor/releases/latest) and run it. That's it.

> The executable is not code-signed, so Windows SmartScreen may warn the first time: *More info → Run anyway*. A SHA-256 checksum is published with each release.

## Features

- **Tabs** and **drag & drop**: drop `.json` files onto the window, the tab bar or the `.exe` icon. Opening another file reuses the running window.
- **Syntax highlighting**, line numbers, auto-indent, word wrap and zoom (Ctrl+wheel).
- **Light and dark themes** (or follow Windows), with a dark title bar.
- **Navigable tree** with search, JSON paths (`$.users[1].name`) and copy key/value/path.
- **Validation** with exact line and column of the error, marked in the gutter.
- **Format, minify, sort keys**, 2/4 spaces or tabs, and repair JSONC (strip comments and trailing commas).
- **Find & replace** with regular expressions, go to line, duplicate/delete/move lines.
- **Color marks** to highlight lines or selections.
- **Tools**: escape/unescape strings, Base64, URL encode/decode, minified copy, document statistics.
- **Configurable UI**: editor font and size, menu/toolbar size, optional icons, **English / Spanish** (automatic or manual).
- **Windows integration**: "Open with" and Explorer context menu entry (per-user, no admin rights).
- Keeps the file's **encoding** (UTF-8, BOM, UTF-16) and **line endings** (CRLF/LF).
- Everything is remembered between sessions in `%APPDATA%\DSKJsonEditor\settings.ini`.

## Screenshots

| Light theme | Settings |
|---|---|
| <img src="docs/screenshots/main-light.png"> | <img src="docs/screenshots/settings-dark.png"> |

| Keyboard shortcuts | About |
|---|---|
| <img src="docs/screenshots/shortcuts-dark.png"> | <img src="docs/screenshots/about-dark.png"> |

## Quick start

1. Run `DSKJsonEditor.exe`, or drag a `.json` file onto it.
2. *File → Associate .json with this app…* to get "Open with" and the context menu entry.
3. Press **F1** for the shortcuts table and **Shift+F1** for the built-in manual.

Try it with [`examples/example.json`](examples/example.json).

### Handy shortcuts

| Action | Shortcut |
|---|---|
| Format / Minify / Sort keys | `Ctrl+Shift+F` / `Ctrl+Shift+M` / `Ctrl+Shift+O` |
| Validate | `F5` |
| Find / Replace / Go to line | `Ctrl+F` / `Ctrl+H` / `Ctrl+G` |
| Toggle tree panel | `F4` |
| Settings | `Ctrl+,` |
| Duplicate / delete / move line | `Ctrl+D` / `Ctrl+Shift+K` / `Alt+↑↓` |

## Build from source

No Visual Studio or SDK needed: it uses the C# compiler that ships with Windows (.NET Framework 4, **C# 5**).

```bat
cd src
build.bat
```

This produces `DSKJsonEditor.exe` in the repository root. More details (Spanish): [docs/BUILDING.es.md](docs/BUILDING.es.md).

A GitHub Actions workflow builds every push and, when you push a tag like `v1.1.0`, publishes a release with the executable and its checksum.

## Documentation

- [User guide (English)](docs/USER_GUIDE.en.md) · [Guía de uso (español)](docs/USER_GUIDE.es.md) — also embedded in the app (*Help → User manual*).

## License

[MIT](LICENSE) © 2026 DSK

<div align="center">

Made with ♥ by [DSK](https://www.dskmusic.com/dsk_dev_redirect.php)

</div>