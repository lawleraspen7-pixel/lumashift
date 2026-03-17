# Packaging

## Rebuild the release

Run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

This produces a self-contained `win-x64` release under:

- `release\publish\LumaShift-Publish-<version>-win-x64`
- `release\portable\LumaShift-Portable-<version>`
- `release\installer`

## Installer location

The Windows installer is written to:

- `release\installer\LumaShift-Setup-<version>.exe`

## What to upload

Upload the installer `.exe` from `release\installer`.

If you want to share a portable build instead, use the versioned folder under `release\portable`.
