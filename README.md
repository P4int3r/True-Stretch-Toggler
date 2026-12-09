# True Stretch Toggler

A lightweight Windows app to apply **True Stretched** resolutions in one click (by disabling your monitors in Device Manager and switching to your chosen stretched resolution) and easily restore your normal native resolution when you're done.

---

## Features

> [!TIP]
> **Simple, fast, and reversible**
> - **One-Click True Stretch**: Automatically disables all connected monitors (laptop screen + external monitors) and switches to your chosen stretched resolution at the highest refresh rate available.
> - **One-Click Restore**: Re-enables all monitors and automatically detects and restores your monitor's native resolution and max refresh rate.
> - **Built-In & Custom Presets**: Comes with 7 popular stretched resolutions sorted from highest to lowest, plus custom `Width × Height` and optional `Rate (Hz)` inputs that save to `config.json`.
> - **Built-In Safety**: Checks if a resolution exists *before* touching your monitors, and automatically re-enables your monitors if switching fails.
> - **Instant & Lightweight**: Single ~66 KB `.exe` with zero installs or background services.

---

## What It Changes (and Restores)

| Setting | When True Stretch Is Applied | When Native Is Restored |
| :--- | :--- | :--- |
| **Monitors (Device Manager)** | Temporarily disables all connected monitors so games stretch cleanly instead of adding black bars | Re-enables all monitors back to normal |
| **Screen Resolution & Hz** | Switches to your selected preset or custom `Width × Height` (at max Hz or your chosen Hz) | Automatically detects and restores your native resolution at max Hz |
| **Saved Settings (`config.json`)** | Remembers your last resolution and any custom presets you save | Kept right next to the `.exe` |

> [!NOTE]
> Nothing is uninstalled or permanently modified. Your monitor drivers, GPU settings, and Windows configuration stay untouched.

---

## Built-In Stretched Presets

| Resolution | Style | Best For |
| :--- | :--- | :--- |
| **`1600×1080`** | Subtle Stretch | Crisp visuals with a mild stretch |
| **`1568×1080`** | True Stretch (~1.45) | Popular balanced stretch & clarity |
| **`1566×1080`** | True Stretch (~1.45) | Slightly tighter ~1.45 stretch |
| **`1440×1080`** | 4:3 Stretched | Sharpest classic 4:3 stretched look |
| **`1440×993`** | True Stretch (~1.45) | Mid-resolution ~1.45 stretch |
| **`1350×1080`** | 5:4 Stretched | Heavy horizontal stretch |
| **`1280×882`** | True Stretch (~1.45) | Lightweight ~1.45 stretch for higher FPS |

---

## How to Use

1. Download **`TrueStretchToggler.exe`** from the [Latest Release](https://github.com/P4int3r/True-Stretch-Toggler/releases/latest) (or build it yourself by running `build.bat`).
2. Double-click **`TrueStretchToggler.exe`** and click **Yes** on the Administrator prompt.
3. Pick a preset from the list, or type your own **`Width`**, **`Height`**, optional **`Rate (Hz)`** (leave blank for max Hz), and optional **`Preset name`**.
4. Click **`Apply True Stretch`** (or double-click any preset).
5. When you're done playing, click **`Restore Native Resolution`** to re-enable your monitors and go back to normal.

> [!IMPORTANT]
> - If a preset says **`Not Added`**, create that custom resolution once in **NVIDIA Control Panel → Change resolution → Customize** (or **CRU**) with scaling set to **Full-screen**, then click **Refresh**.
> - Clicking Apply on a **`Not Added`** preset will **not** crash your PC — it safely cancels without touching your monitors.
> - In games like Valorant, set display mode to **Windowed Fullscreen** so True Stretch fills the whole screen.

---

## Can This Get You Banned?

> [!TIP]
> **No.** This app will **not** get you banned.

- **No game modification or injection**: It never touches game files, reads game memory, injects DLLs, or runs an overlay.
- **Standard Windows actions only**: It only automates two built-in Windows actions you can already do manually — disabling/enabling monitors in **Device Manager** and changing your desktop resolution in **Display Settings**.
- **Zero background process**: You can close **`TrueStretchToggler.exe`** right after clicking **Apply True Stretch** before you even launch your game.

> [!CAUTION]
> Always click **`Restore Native Resolution`** when you finish playing so your monitors are re-enabled for normal desktop use.

---

## Will This Lower My FPS?

> [!TIP]
> **No.** Stretched resolutions render fewer pixels than native `1920×1080`, so FPS stays the same or slightly improves.
> - **Windows 11 Tip**: Make sure **Settings → System → Display → Graphics → Default graphics settings → Optimizations for windowed games** is turned **On** so **Windowed Fullscreen** bypasses DWM composition for maximum FPS and zero micro-stutters.

---

## Build from Source

No Visual Studio or .NET SDK needed — compiles directly using Windows' built-in C# compiler:

```bat
build.bat
```

---

## Requirements

> [!WARNING]
> - Windows 10 / Windows 11 (64-bit)
> - Administrator privileges (needed to toggle monitors in Device Manager)
> - Custom resolutions added in NVIDIA Control Panel / AMD Adrenalin / CRU with **Full-screen** scaling
