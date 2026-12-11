# Changelog

All notable changes. Versions follow [Semantic Versioning](https://semver.org/).

## [0.2.0] - 2026-12-11

Hardware modules.

### Added
- New action types: power plan settings (active plan, AC and DC), NVIDIA driver settings (global profile through
  NVAPI DRS, restored to the previous value or to the driver default), device enable/disable, display refresh rate.
- GPU page: hardware-accelerated GPU scheduling on/off, multiplane overlay off, NVIDIA power management mode,
  Low Latency Mode, V-Sync force off, shader cache size, threaded optimization. AMD and Intel guidance (information only).
- Mouse & Keyboard page: pointer precision, pointer speed 6/11, keyboard repeat, Filter/Sticky/Toggle Keys
  shortcuts. Changes reach the running session immediately; accessibility changes ask for consent.
- USB & HID page: USB selective suspend, and per-device "Allow the computer to turn off this device" for connected
  USB input devices.
- Network page: power-saving properties and interrupt moderation of each physical adapter (only the ones its
  driver offers); Wi-Fi and Bluetooth disable, only while Ethernet is connected.
- Display page: switch a display to its highest refresh rate when it runs below it; latency concepts explained.
- PCI Express link power management off (CPU & Power).
- Device-specific tweaks are generated for the hardware found and use the same engine, journal and Restore Center.

## [0.1.0] - 2026-12-11

First release: the foundation.

### Added
- Hardware detection: CPU, GPU (vendor, driver, real VRAM, hybrid), motherboard/BIOS, memory, storage, displays
  (refresh rates per output), input devices, network adapters. No identifying data is read.
- Windows detection: edition/build, Windows 10 vs 11, modified/debloated installation signals, missing services
  and components.
- Declarative tweak database with 28 optimizations (Windows, Privacy, Security & Updates, CPU & Power, Gaming),
  validation, evidence classes and compatibility states.
- Tweak engine: dependency resolution, conflict detection (explicit and same-target), original-value capture,
  verification with automatic rollback, pending-changes journal with crash recovery, "Reverted by Windows"
  detection with explicit reapply.
- Snapshots: capture, compare, per-value restore, export/import (validated). System Restore point creation.
- Restore Center: individual, selected and complete restoration; history.
- Services manager with knowledge base and protected services.
- Startup manager (Task Manager compatible enable/disable).
- Interactive cleanup with preview, exclusions, safe deletion and custom folders.
- WPF interface with black and violet identity, per-monitor DPI awareness, information panel for every function.
- Command line: `--apply`, `--restore`, `--restore-all`, `--snapshot`, `--verify`, `--list-applied`, `--recover-journal`.
- Inno Setup installer (x64 only) that asks on uninstall whether to restore changes and delete app data.
- GitHub Actions: tests, installer build and SHA-256 on tagged releases.
