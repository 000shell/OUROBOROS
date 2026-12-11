# Decisions

## D-001 Technology stack — C# / .NET 10 / WPF
- **Runtime:** .NET 10 (LTS, supported until Nov 2028). .NET 8 ended Nov 2026 and is excluded (spec 0.3).
- **UI:** WPF. Mature on Windows 10 and 11, per-monitor DPI aware v2 via application manifest, full control over
  a custom dark theme, no extra runtime (WinUI 3 needs the Windows App SDK runtime, which breaks the
  "install nothing else" rule unless bundled, and its unpackaged deployment is less reliable on debloated systems).
- **System access:** WMI (System.Management), Microsoft.Win32.Registry, ServiceController, P/Invoke. All first-party.
- **Distribution:** `dotnet publish` self-contained, win-x64. The user installs nothing else (spec 0.2).
- **Alternatives rejected:** C++/Win32 (much slower UI work, more memory-safety risk in a tool that edits the
  registry as admin); Rust + egui/Tauri (Tauri needs WebView2, which KernelOS-style debloated systems may lack).

## D-002 Installer — Inno Setup 6
Free, scriptable, runs headless in CI, supports `[Code]` Pascal for the uninstall questions (restore tweaks?
delete app data?) required by spec 0.2. Installs per-machine to Program Files.

## D-003 Workspace split
The repository holds source, public documentation and sanitized reports only. Raw lab data, hardware inventories
with identifying strings, research notes, and the local session memory (PROJECT_MEMORY.md, SESSION_HANDOFF.md,
git-ignored) stay on the development machine. Sanitized lab reports are committed under `Documentation/Benchmarks`.

## D-004 Declarative tweak database
Tweaks live in `src/Ouroboros.Core/Data/Tweaks/*.json` (one file per category), embedded in the assembly. A tweak is a
list of typed actions (registry value, service start type, power setting, ...). The engine derives
snapshot, apply, verify and restore from the action type, so no tweak carries its own script. This keeps
every tweak independently manageable and auditable (spec 8).

## D-005 Elevation model
The app manifest is `asInvoker`. Read-only pages work without admin. Any page that changes the system
shows a "Restart as administrator" button when the process is not elevated. This is least privilege
(spec 28) without a separate elevated helper process.

## D-006 App data
`%LocalAppData%\OUROBOROS\` holds `snapshots\`, `journal\`, `history.jsonl`, `logs\`, `settings.json`.
Note: an elevated process run by the same user resolves the same `%LocalAppData%`.

## D-007 License — MIT
All dependencies are MIT (.NET runtime, xUnit). Icon and art are original.

## D-008 NVIDIA settings through NVAPI DRS
Global driver settings are written with `nvapi64.dll` (installed with the driver, user mode) using function and
setting IDs from the MIT-licensed NVAPI SDK headers. No third-party tool is bundled and no kernel driver is loaded.
A setting that was at the driver default is restored by deleting it, not by writing a guessed default.

## D-009 Device-specific tweaks are generated
Network adapter properties, radios, USB input devices and displays differ per PC, so their tweaks are generated
from detection and identified by an encoded device ID. They reuse the engine, so they get the same capture,
journal, conflict and restore behavior as database tweaks.
