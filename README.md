# LumaShift Editor

LumaShift Editor is a Windows desktop app for fast display-look adjustments, saved looks, recovery actions, and quick visibility tuning for games and desktop use.

## Features

- Fast editor controls for brightness, contrast, gamma, vibrance, and advanced scene adjustments
- Saved looks with save, load, rename, duplicate, import, and export flows
- Recovery actions to restore the previous look or the captured Windows baseline
- Tray support, startup behavior options, and configurable hotkeys
- Self-contained Windows release with installer and portable distribution options

## Installation

### Installer

1. Download `release\installer\LumaShift-Setup-0.9.0.exe`.
2. Run the installer.
3. Choose an install location.
4. Optionally create a desktop shortcut.
5. Launch `LumaShift` from Start Menu or the installed folder.

### Portable

1. Download `release\portable\LumaShift-Portable-0.9.0.zip`.
2. Extract it to any folder.
3. Run `LumaShift.exe`.
4. Keep the extracted files together if you move the portable build.

## Where Settings Are Stored

User settings and state are stored under:

`%LocalAppData%\NvidiaQuickSwapper`

## Build

Run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

## License

This project is licensed under the MIT License. See [LICENSE](C:\Users\lawle\OneDrive\Desktop\nvidia%20quick%20swapper\NvidiaQuickSwapper\LICENSE).
