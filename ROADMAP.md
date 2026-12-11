# Roadmap

Versions follow [Semantic Versioning](https://semver.org). The order can change.

## 0.1.0 — First release
- [x] Game library: folders and single files, live updates, missing games marked
- [x] Box art, favorites, filters and sorting
- [x] Install and update xemu
- [x] System files setup
- [x] Per-game settings
- [x] Launch games and track play time
- [x] License and README
- [ ] Portable zip build, tested on a computer without .NET
- [ ] Version number set in the app
- [ ] GitHub release

## 0.2.0 — Control while playing
- [ ] "Now playing" bar: game name, running time, Pause / Resume, Restart, Stop
- [ ] Track the current disc when it is swapped from the xemu menu

## 0.3.0 — Easier setup
- [ ] Download the open-source [xemu-dashboard](https://github.com/xemu-project/xemu-dashboard) hard disk image
- [ ] Convert Redump images and game folders to XISO
- [ ] Choose a specific controller per port
- [ ] Compatibility status from the xemu compatibility list

## Later
- [ ] Linux and Steam Deck
- [ ] macOS
- [ ] Add games to Steam, controller-friendly big-screen mode
- [ ] More languages
- [ ] Project website

## Developer notes

### Sharing code across platforms
.NET MAUI has no official Linux support, so Linux needs another UI (for example Avalonia). To prepare, without changing behaviour:

```
XemuManager.Core          database, scanning, downloading, launching
XemuManager.ViewModels    new: the logic of every page, no MAUI dependency
XemuManager.Desktop       XAML, theme and Platforms/ only
```

- Move to `ViewModels`: all view models, `SettingSections`, `GamePlayer`
- Put the MAUI calls they make behind interfaces: `IDialogs`, `INavigator`, `IFilePicker`, `IUiThread`, `IThemeService`; replace `Color` with a hex string
- Move to `Core`: region names and the fallback title, adding single game files, user-facing download error messages
- Remove duplicates: the `.iso` / `.xiso` extensions, reading the chosen system file, the data folder path, and `LibraryScanner` next to `GameLibrary`

### Control bar
- Talk to xemu over QMP (`stop`, `cont`, `system_reset`, `quit`); `XemuLauncher` already takes a `qmpPort`
- xemu keeps its own window. Embedding the picture was left out: it needs Windows-only window reparenting, with input and fullscreen problems
- Disc swaps: `query-block` gives the current disc (`ide0-cd1`), the `DEVICE_TRAY_MOVED` event marks a change. Not verified yet

### Tests
The test project is empty; Core needs unit tests.

## Principles
- Core has no UI dependency
- Never change the user's xemu settings by accident: per-game settings go into separate files
- Never ship or download copyrighted files (MCPX, BIOS, Microsoft dashboard, games)
