# Changelog

All notable changes. Versions follow [Semantic Versioning](https://semver.org/).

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
