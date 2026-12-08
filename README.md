# True Stretch Toggler

A lightweight Windows 11 C# utility to cleanly apply **True Stretched** resolutions (disabling present monitors via Win32 `SetupAPI` and switching display modes at the highest available or custom refresh rate) and restore your native resolution in one click.

---

## Features

> [!TIP]
> **Fast, safe, and reversible**
> - **Instant Native Startup**: Pure Win32 (`setupapi.dll`, `cfgmgr32.dll`, `user32.dll`) with zero WMI or external runtime dependencies (~57 KB standalone `.exe`).
> - **Global Monitor & Native Detection**: Automatically detects *all* present monitors (integrated laptop panels & external displays) and reads your true hardware native resolution via Win32 `QueryDisplayConfig`.
> - **Built-In & Custom Presets**: Includes 7 popular stretched presets sorted high-to-low, custom `Width × Height @ Hz` input, portable `config.json` saving, and live `Hz` / `Not Added` / `ACTIVE` badges.
> - **Built-In Safety**: Pre-checks mode availability before touching monitors, validates modes with `CDS_TEST`, and automatically rolls back (re-enables monitors) if switching fails.

---

## What Gets Changed (and Restored)

| Component | API / Mechanism | When True Stretch Applied | When Native Restored |
| :--- | :--- | :--- | :--- |
| **Present Monitors** | Win32 `SetupAPI` (`DIF_PROPERTYCHANGE`) | All connected monitors disabled (`DICS_DISABLE`) so Windows stops enforcing native EDID scaling | All present monitors re-enabled (`DICS_ENABLE`) |
| **Display Resolution & Hz** | Win32 `ChangeDisplaySettings` (`CDS_TEST` + `CDS_UPDATEREGISTRY`) | Switches to selected `Width × Height` at highest available Hz (or user-specified Hz) | Auto-detects hardware preferred native resolution via `QueryDisplayConfig` and restores at max Hz |
| **User Config** | Portable `config.json` next to `.exe` | Saves last used `Width`, `Height`, `Hz`, and any custom presets | Preserved across sessions |

> [!NOTE]
> Nothing is permanently modified or uninstalled. Your monitor drivers, NVIDIA/AMD profiles, and Windows display settings remain intact.

---

## Built-In Stretched Presets

| Resolution | Category / Style | Notes |
| :--- | :--- | :--- |
| **`1600×1080`** | Subtle Stretch (High Clarity) | Mild stretch with near-native sharpness |
| **`1568×1080`** | True Stretch ~1.45 (Meta) | Popular balanced true-stretch ratio |
| **`1566×1080`** | True Stretch ~1.45 (Subtle) | Slightly tighter ~1.45 true-stretch variant |
| **`1440×1080`** | 4:3 Stretched (Sharpest) | Classic 4:3 stretched at full 1080p vertical clarity |
| **`1440×993`** | True Stretch ~1.45 (Crisp) | Mid-resolution ~1.45 true stretch |
| **`1350×1080`** | 5:4 Stretched (Heavy) | Aggressive horizontal stretch |
| **`1280×882`** | True Stretch ~1.45 (High FPS) | Lightweight ~1.45 true stretch for maximum FPS |

---

## How It Works

> [!IMPORTANT]
> 1. **Checks Current Status**: Queries live resolution, auto-detects hardware native resolution via `QueryDisplayConfig`, scans all supported display modes in a single pass, and lists every present monitor.
> 2. **Apply True Stretch**: Pre-checks that the chosen `Width × Height` (and optional `Hz`) exists in Windows display modes, disables all present monitors, validates the mode with `CDS_TEST`, and applies it. If `ChangeDisplaySettings` fails, monitors are automatically re-enabled.
> 3. **Restore Native Resolution**: Re-enables all present monitors, waits for EDID re-initialization, detects the native resolution at maximum Hz, and restores it.
> 4. **Auto-Refresh**: Listens to Windows `DisplaySettingsChanged` events so external resolution or monitor changes update live.

---

## Usage

1. Download **`True Stretch Toggler.exe`** from the [Latest Release](https://github.com/P4int3r/True-Stretch-Toggler/releases/latest) (or build from source with `build.bat`).
2. Double-click **`True Stretch Toggler.exe`** and accept the Administrator UAC prompt.
3. Select a preset from **DEFAULT PRESETS** / **CUSTOM PRESETS**, or enter a custom **`Width`**, **`Height`**, optional **`Rate (Hz)`** (leave blank for max Hz), and optional **`Preset name`**.
4. Click **`Apply True Stretch`** (or double-click a preset).
5. When finished playing, click **`Restore Native Resolution`** to re-enable your monitors and return to native resolution.

> [!WARNING]
> - Presets marked **`Not Added`** must first be created as custom resolutions in **NVIDIA Control Panel → Change resolution → Customize** (or **CRU**) with scaling set to **Full-screen**. Clicking Apply on a `Not Added` preset will safely abort without touching your monitors.
> - In games like Valorant, set display mode to **Windowed Fullscreen** for True Stretch to fill the screen.

---

## Build from Source

No Visual Studio or .NET SDK is required — compiles directly using Windows' built-in `.NET Framework 4.x` `csc.exe`:

```bat
build.bat
```

---

## Will This Hurt FPS or Crash My Display?

> [!TIP]
> **No.** It will **not** lower your FPS or crash your system.

- **Lower GPU pixel load**: Stretched resolutions render fewer pixels than native `1920×1080` (e.g., `1280×882` renders ~45% fewer pixels), keeping FPS the same or slightly higher.
- **Zero background overhead**: No hooks, overlays, or background services — you can close the app immediately after clicking **Apply True Stretch**.
- **Safe mode validation**: Every switch is pre-checked against Windows' supported display modes and dry-run tested with `CDS_TEST`, with automatic monitor rollback on error.

> [!CAUTION]
> Always use **`Restore Native Resolution`** when you're done so your monitors are re-enabled in Device Manager for normal desktop use.

---

## Requirements

> [!WARNING]
> - Windows 10 / Windows 11 (x64)
> - Administrator privileges (auto-requested via UAC manifest)
> - Custom resolutions added in NVIDIA Control Panel / AMD Adrenalin / CRU (with Full-screen scaling)
