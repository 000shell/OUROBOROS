<p align="center"><img src="assets/ouroboros-256.png" width="96" alt="OUROBOROS logo"></p>

<h1 align="center">OUROBOROS</h1>

<p align="center">A transparent, hardware-aware and fully reversible Windows optimization tool.</p>

<p align="center"><b>English</b> | <a href="README.pt-BR.md">Português (Brasil)</a></p>

---

OUROBOROS detects your hardware and your Windows installation, shows only the optimizations that apply to
your PC, explains exactly what each one changes, and records the original value of every setting before it
touches it, so every change can be undone.

It does not promise impossible gains. Every optimization shows its FPS effect: the measured value, "No FPS gain" or
"FPS: not measured". Most of them are about privacy, cleanup and comfort, and do not raise FPS.

![Dashboard](Documentation/screenshots/Dashboard.png)

## Features

| Area | What it does |
| --- | --- |
| Hardware detection | CPU (vendor, cores/threads, instruction sets), GPUs (vendor, driver, real VRAM, hybrid graphics), motherboard and BIOS, memory modules, storage, monitors (resolution, refresh rates, connection), mouse/keyboard bus, network adapters, and whether it is a laptop. No serial numbers, MAC addresses or IDs are read. |
| Windows detection | Edition and build, Windows 10 vs 11, and signs of a modified/debloated installation (custom builds, missing services and components, heavy policy use). Every tweak checks the services and components it needs instead of assuming stock Windows. |
| Presets | Basic, Balanced and Extreme in one click from the Dashboard, built only from the database below, with a preview first. Anti-cheat sensitive changes and optional tweaks are never part of a preset. |
| Tweak database | 95 individually controlled optimizations across Windows, Privacy, Visual Effects, CPU & Power, Gaming, GPU, Display, Storage & Memory, Keyboard, Mouse, USB & HID and Network, plus device-specific ones generated for your network adapters, USB input devices and displays. Each has a description, technical explanation, benefits, drawbacks, risk, evidence class, requirements, dependencies and conflicts. |
| Compatibility engine | States: Compatible, Hardware specific, Experimental, Unsupported, Not detected, Blocked by dependency, Blocked by conflict. |
| Dependency and conflict manager | Resolves dependencies in order, blocks explicit conflicts and any two tweaks that change the same setting, and restores dependents first. |
| Snapshots and journal | Original values are stored per change. A pending-changes journal is written before every change; if OUROBOROS is interrupted, it offers to restore on next start. Full snapshots can be taken, compared with the current state, restored value by value, exported and imported. |
| Restore Center | Undo one change, a selection or everything. "Reverted by Windows" detection on every launch, with an explicit Reapply button (never silent). Modification history. System Restore point creation. |
| Services manager | Services that are safe to turn off, with purpose and side effects. One service at a time; protected services never appear. |
| Apps | Removes apps that come with Windows, for your account only, and installs them again. |
| Profiles | Saves the applied tweaks to a file to repeat them on another PC or after reinstalling Windows, with a preview. |
| Startup manager | Run keys (user, machine, 32-bit) and Startup folders with publisher and path. Uses the same switch as Task Manager, so entries are never deleted. |
| Cleanup | 13 categories (temp files, shader caches per GPU vendor, thumbnails, Recycle Bin, Windows Update cache, browser caches, crash dumps, error reports, old servicing logs) plus custom folders. Scan first, inspect and exclude files, then delete. Locked files are skipped. Links are never followed and system folders cannot be added. |
| GPU | Hardware-accelerated GPU scheduling, multiplane overlay, and NVIDIA driver settings written to the global profile with the driver's own API (user-mode NVAPI; no kernel driver). AMD and Intel: guidance only. Controls for vendors you do not have are hidden. |
| Mouse, keyboard, USB | Pointer precision and speed, keyboard repeat, accessibility shortcuts (with consent), USB selective suspend, per-device USB power management. Changes apply to the running session. |
| Network and display | Connection diagnosis with before/after comparison, test with the connection in use, DNS comparison, route, network backup, adapter power saving where the driver offers it, Wi-Fi/Bluetooth disable only while Ethernet is connected, refresh-rate fix for displays running below their maximum. No "lower ping" claims. |
| Lab results | Tweaks measured in the OUROBOROS lab show the result and the hardware it was measured on. Tweaks measured worse are kept out of presets. |
| Languages | English, Portuguese (Brazil), Spanish, French and Russian, switchable at any time. The guides are in English and Portuguese. |

![Windows optimizations](Documentation/screenshots/Windows.png)

Planned: game profiles and Dynamic Game Mode, more lab measurements, automatic optimization, performance
profiles and the BIOS assistant.
See [CHANGELOG.md](CHANGELOG.md) and [Known issues](Development/Known_Issues.md).

## Supported systems

- Windows 10 (build 17763 / 1809 or newer) and Windows 11, **x64 only**. ARM64 and 32-bit Windows are refused.
- Modified Windows builds (LTSC, IoT, debloated distributions) are supported through capability detection.
- Displays at 100–200 % scaling and multiple monitors with different scaling (per-monitor DPI aware).

## Requirements

**None.** The installer contains everything OUROBOROS needs, including the .NET runtime. Administrator rights
are needed to install and to run: OUROBOROS always starts as administrator (Windows shows the UAC prompt).

## Installation

1. Download `OUROBOROS-Setup-<version>.exe` and its `.sha256` file from
   [Releases](https://github.com/000shell/OUROBOROS/releases).
2. Verify the download (see below).
3. Run the installer.

### SmartScreen and antivirus warnings

OUROBOROS releases are **not code-signed yet**.
Windows SmartScreen may say "Windows protected your PC". Choose **More info → Run anyway** only after you
verified the hash. Some antivirus products flag unsigned tools that change system settings; the full
source is in this repository and every release is built by GitHub Actions from that source.

### Verify the SHA-256 hash

```powershell
Get-FileHash .\OUROBOROS-Setup-<version>.exe -Algorithm SHA256
```

Compare the result with the hash in `OUROBOROS-Setup-<version>.exe.sha256` and in the release notes. If they do
not match exactly, do not run the file.

## Usage

- Each option is a card with its name, one short line and **Apply**. **Revert** appears once it is applied.
- **Hover the icons** on a card: ⚠ is an anti-cheat notice, the circular arrow means a restart is needed, the star marks
  what is recommended for your PC. Hover the text to see possible disadvantages.
- **Apply recommended** applies several at once, after a preview.
- Before the first change of a session OUROBOROS creates a **System Restore point** and an **OUROBOROS
  snapshot** (both can be turned off in Settings).
- Undo anything in the **Restore Center**.

Command line (used by the uninstaller and for automation):

```
OUROBOROS.exe --apply <id>...   --restore <id>...   --update <id>...   --restore-all   --snapshot <name>
OUROBOROS.exe --verify          --list-applied      --recover-journal
```

Full guides: [User Guide](Documentation/User_Guide.md) · [Optimization Guide](Documentation/Optimization_Guide.md) ·
[Installation](Documentation/Installation_Guide.md) · [Troubleshooting](Documentation/Troubleshooting.md) ·
[Privacy and safety](Documentation/Privacy_and_Safety.md).

## Security and privacy

- Always runs as administrator (since 0.3.2), so machine-wide changes apply without a restart. Nothing changes
  until you press Apply.
- Never changes Defender, the firewall or Windows Update.
- Never loads kernel drivers, never reads or writes game memory, never injects into games.
- No telemetry and no accounts. The network is used only when you start a network test or open a link.
- Cleanup only deletes files it showed you, inside its own category folders, and never follows links.

## Building from source

Requirements: .NET 10 SDK, Inno Setup 6 (for the installer).

```powershell
git clone https://github.com/000shell/OUROBOROS
cd OUROBOROS
dotnet test                     # unit and live-registry tests
dotnet run --project src/Ouroboros.App
./build.ps1                     # tests, self-contained publish, installer, SHA-256
```

See the [Developer Guide](Documentation/Developer_Guide.md) and [Architecture](Development/Architecture.md).

## Contributing

Issues and pull requests are welcome. New tweaks must include a technical explanation, honest evidence
class, requirements, and references; they must pass `TweakRepository.Validate`. Please do not submit
tweaks copied from closed-source tools.

## License

[MIT](LICENSE). The icon and all artwork are original to this project.
