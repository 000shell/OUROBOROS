# Development Log

## 2026-12-11 — v0.1.0

**Completed**
- Toolchain: .NET 10 SDK and Inno Setup 6.7.4 installed portably.
- Core: detection (hardware, Windows customization), declarative tweak model + validation, engine (evaluate, plan,
  apply with verification and rollback, restore, reverted detection, reapply, journal recovery), state store,
  snapshots, restore points, services manager + knowledge base (55 services), startup manager, cleanup engine.
- Tweak database: 28 tweaks in 5 categories.
- App: WPF UI with 14 pages, dialogs, CLI, page capture mode.
- Installer, build script, CI workflow, documentation.

**Tests performed**
- 32 automated tests (engine with fake system, live HKCU registry round trips for all value kinds, cleanup safety,
  database validation). All pass.
- Live CLI: `--apply win.menu-delay.zero` → value written; `--restore-all` → original REG_DWORD 10 restored.
- Installer: silent install of 0.0.9, apply a tweak, silent upgrade to 0.1.0 (version updated, applied state kept),
  `--restore-all` from the installed exe, silent uninstall (program files, uninstall key and shortcut removed,
  app data kept). The interactive uninstall questions were not exercised automatically (they need clicks).
- Visual check of every page via `--capture`.

**Discovered** — see PROJECT_MEMORY.md "Lessons".

**Not tested** — Windows 11, AMD/Intel hardware, 150–200 % scaling on a real second monitor (manifest is
PerMonitorV2; layout uses DIPs), non-admin account flow.

## 2026-12-11 � v0.2.0
- Engine generalized to non-registry actions through `ISystemAccess` extended settings; FakeSystem extended.
- NVAPI: the driver on the lab PC (621.47) rejected the 12328-byte NVDRS_SETTING (-9, incompatible struct version);
  added fallback to the 12320-byte layout. Read-only live test passes.
- Lab PC: System Restore point and OUROBOROS snapshot created before live tests. Apply/verify/restore round trips
  passed for USB selective suspend (checked with powercfg), Filter Keys shortcut, NVIDIA shader cache size and
  threaded optimization (engine read-back), and USB input device power management (checked in the registry).
  All values were restored.

## 2026-12-17 - v0.3.2
- Manifest changed to `requireAdministrator` at the owner's request (D-005): OUROBOROS always starts elevated.
  Installer "Start OUROBOROS" entry uses `shellexec` so UAC can run.
- Start-up error dialog shortened to the title plus "Restart as administrator" / "Cancel".
- Tests: 44 pass. The built exe carries `requestedExecutionLevel level="requireAdministrator"`.

## 2026-12-17 - v0.3.1
- Bug: 0.3.0 did not start without admin rights ("Requested registry access is not allowed"). `WindowsDetector.CountValues`
  walked `HKLM\SOFTWARE\Policies\Microsoft` and threw on `Windows\IPSec\Policy`, a stock key only SYSTEM and
  administrators can read. Found on a PC where UAC had just been turned back on: until then everything ran elevated,
  which is why the non-admin flow (listed as "Not tested" in v0.1.0) never hit it.
- Fix: `WindowsDetector.TryOpen` treats unreadable keys as missing; all registry reads in the detector use it.
  The start-up error dialog now offers "Restart as administrator" and shows the log path.
- Tests: 44 automated tests pass (new: a key denied to the current user is skipped). Live check: the Release build
  started without admin rights on the affected PC and reached the Dashboard.

## 2026-12-17 - v0.3.0
- Presets and optimization score built from the tweak database (Optimizer.cs); 23 new tweaks in 5 new files.
- Lab: CS2 (Dust2) on the lab PC, System Restore point and snapshot first, every setting restored afterwards.
  Results stored per tweak (`lab`, `labWorse`) and shown in the UI.
- Portuguese interface (Lang.cs): table of English keys, regex patterns for generated text, sentence fallback.
  A capture check lists any visible or tweak text still in English.
- Fixed per-user services: Windows only accepts start type changes on the template service.
- New interface, animations (Anim.cs, CSS cubic-bezier curves), smooth scrolling; intro and snake logo removed.
- Tests: 43 automated tests pass. UI tour through every group, tab, dialog, file list, comparison window and
  text box menu on the installed build; silent uninstall keeps app data; reinstall.
