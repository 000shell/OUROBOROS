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
