<p align="center">
  <img src="assets/logo/xemu-manager.png" alt="XEraBox logo" width="140">
</p>

<h1 align="center">XEraBox</h1>

<p align="center">A game library and launcher for <a href="https://xemu.app">xemu</a>, the original Xbox emulator.</p>

<p align="center"><a href="https://github.com/XEraBox/XEraBox/releases">Download</a> · <a href="https://xerabox.github.io">Website</a> · <a href="ROADMAP.md">Roadmap</a></p>

xemu is a great emulator, but it has no game library: you pick a disc image through a file dialog every time, and its settings are the same for every game. XEraBox puts your games in one place, with box art, and starts them with one click.

> **Status:** early development.

![The library](docs/screenshots/library.png)

## Features

- **Game library** — add folders or single ISO files; title, title ID and region are read from the game itself
- **Box art** — downloaded automatically, or choose your own picture
- **Always up to date** — new, deleted and moved games are noticed on their own, including when a drive is plugged in
- **Favorites, recently played, search and sorting**
- **Install and update xemu** from inside the app, in any folder you like
- **Portable or standard** — keep everything in the app folder and carry it on a USB drive, or keep your data in your Windows user folder
- **Updates itself** — tells you when a new version is out and installs it
- **System files** — choose your MCPX, BIOS and hard disk image once; they are checked before a game starts
- **Per-game settings** — graphics, audio, system, controller and network settings for each game, without touching your global ones
- **Play time** tracked per game
- Dark and light theme
- First-start setup that walks you through all of the above

| Per-game settings | System files |
|---|---|
| ![Per-game settings](docs/screenshots/game-settings.png) | ![System files](docs/screenshots/system-files.png) |

## Requirements

- Windows 10 (1809) or newer. Other platforms are on the [roadmap](ROADMAP.md).
- Your own copies of the files xemu needs: **MCPX boot ROM**, **flash BIOS** and a **hard disk image**. See the [xemu documentation](https://xemu.app/docs/required-files/).
- Games as **XISO** images. Redump images and extracted game folders need to be converted first, for example with [extract-xiso](https://github.com/XboxDev/extract-xiso).

## Getting started

1. Download from [Releases](https://github.com/XEraBox/XEraBox/releases): the installer (`-setup.exe`), or the `.zip` to just unpack and run.
2. Start the app and follow the setup: language, where to keep your data, your system files and games folder.
3. Open **Emulator** and install xemu.
4. Select a game and press **Play**. Double-click a game for its settings.

## Languages

English, فارسی, العربية, Deutsch, Español, Français, Italiano, Português (Brasil), Русский and 简体中文. Missing yours, or found a mistake? It's a single text file: see [Translating XEraBox](docs/TRANSLATING.md).

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/XEraBox/XEraBox.git
cd xemu-manager
dotnet workload install maui-windows
dotnet run --project src/XemuManager.Desktop
```

## Project layout

```
src/
  XemuManager.Core/       Logic without UI: reading discs, library, database, xemu
  XemuManager.Desktop/    .NET MAUI app: pages and view models
tests/
  XemuManager.Core.Tests/ Tests for Core
```

Built with C#, .NET MAUI, CommunityToolkit.Mvvm and Entity Framework Core with SQLite.

## Credits

- [xemu](https://github.com/xemu-project/xemu) — the emulator
- [xdb](https://github.com/xemu-project/xdb) — box art
- [Xenia Canary](https://github.com/xenia-canary/xenia-canary) — runs the Xbox 360 games
- [x360db](https://github.com/xenia-manager/x360db) — Xbox 360 game names and box art
- [Xenia Manager](https://github.com/xenia-manager/xenia-manager) — the inspiration
- [Kenney Input Prompts](https://kenney.nl/assets/input-prompts) (CC0) — controller button icons
- [libretro/retroarch-assets](https://github.com/libretro/retroarch-assets) (CC BY 4.0) — the Xbox and Xbox 360 icons on games without box art
- [SDL](https://libsdl.org) and [SDL3-CS](https://github.com/ppy/SDL3-CS) — finding your game controllers

## Legal

XEraBox does **not** include or download any copyrighted Microsoft files (MCPX boot ROM, BIOS, dashboard) or games. You must dump these from hardware you own. Game names and box art belong to their owners.

XEraBox is an independent community project and is not affiliated with the xemu project or Microsoft.

## License

[GPL-3.0](LICENSE)
