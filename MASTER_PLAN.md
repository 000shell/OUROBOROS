# MASTER PLAN

Source of truth for scope: the master specification kept by the project owner (Section 0 binding decisions win).

| Version | Scope | Status |
| --- | --- | --- |
| v0.1.0 | Hardware + Windows detection, customization detection, snapshot, restore center, tweak database, services manager, startup manager, cleanup, base UI and identity, installer | Done (2026-12-11) |
| v0.2.0 | GPU modules (NVIDIA, AMD, Intel), mouse and keyboard (FilterKeys, repeat, acceleration), USB and HID (selective suspend, device power), network (adapter power, Wi-Fi/Bluetooth with Ethernet check, DNS), display (refresh-rate check, HAGS, windowed optimizations) | Next |
| v0.3.0 | Benchmark laboratory (PresentMon, CS2 workshop benchmark, non-AI reboot runner), results database + impact badges, game detection and profiles, Dynamic Game Mode (tray, journal) | Planned |
| v0.4.0 | Personalized automatic optimization with preview, performance profiles (Competitive, Max FPS, Low Latency, Stability, Balanced, Custom; import/export), advanced conflict handling, BIOS assistant, advanced diagnostics (timer resolution, DPC/ISR via ETW, MSI mode view, power plan analysis) | Planned |
| v1.0.0 | All Section 35 completion criteria met | Planned |

## Phases (spec 34) mapped to versions

- Phases 1, 5–8, 10–11 for the v0.1 foundation: done.
- Phase 2 (competitor research) and 3 (open-source research): feed v0.2–v0.4 tweak additions. Notes live in the
  private folder only (spec 0.8).
- Phase 4 (lab) and 9 (benchmarking): v0.3.

## Rules carried by every version

Complete, tested, committed, released on GitHub before the next starts. Update SESSION_HANDOFF.md,
PROJECT_MEMORY.md and CHANGELOG.md at the end of each version.
