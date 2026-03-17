# LumaShift compatibility notes

LumaShift is a system-wide display look switcher. It changes the desktop without overlays, DLL injection, or game hooking.

Works best:
- Borderless fullscreen
- Windowed mode
- SDR desktops

May be limited:
- Exclusive fullscreen can ignore or reset color changes
- HDR can reduce or override gamma-ramp adjustments
- GPU drivers, display utilities, calibration tools, or night-light software can overwrite the active look

Validated locally in this workspace:
- App launch and tray behavior
- Apply current look
- Restore previous look
- Restore default look
- Fullscreen color-effect path wiring

Not fully validated in this workspace:
- Real gameplay behavior in specific games
- Borderless versus exclusive fullscreen behavior across multiple titles
- HDR interactions across different monitors and GPUs
