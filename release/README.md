# LumaShift Editor Release

Files intended for public upload:

- `installer\LumaShift-Setup-0.9.0.exe`
- `portable\LumaShift-Portable-0.9.0.zip`
- `CHANGELOG.md`
- `LICENSE`

## Rebuild

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

## Verify Install

1. Run the installer from `release\installer`.
2. Confirm `LumaShift` appears in Start Menu and Apps & Features.
3. Confirm the optional desktop shortcut appears when selected.
4. Launch from Start Menu, Desktop shortcut, and install folder.
5. Confirm settings still persist under `%LocalAppData%\NvidiaQuickSwapper`.

## Distribution

Upload the installer `.exe` for standard users.
Upload the portable `.zip` for users who want a non-installed build.
