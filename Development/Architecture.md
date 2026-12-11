# Architecture

```
┌──────────────────────── Ouroboros.App (WPF, OUROBOROS.exe) ────────────────────────┐
│ MainWindow ─ nav ─ Pages (Dashboard, Hardware, TweakList, Services, Startup,        │
│                           Cleanup, Restore, Settings, Docs)                          │
│ Infrastructure: AppState (composition root) · Changes (the only path to apply/      │
│                 restore: preview → warnings → elevation → safety net → engine)       │
│                 Cli (--apply/--restore/--restore-all/--snapshot/--verify …)          │
└───────────────────────────────────────┬─────────────────────────────────────────────┘
                                        │
┌──────────────────────────── Ouroboros.Core ─────────────────────────────────────────┐
│ Detection   HardwareDetector (WMI + Win32) · WindowsDetector (customization signals) │
│ Tweaks      TweakDefinition/TweakAction model · TweakRepository (load + validate)     │
│ Engine      TweakEngine: Evaluate · Plan (deps/conflicts) · Apply · Verify · Restore  │
│             · FindReverted · Reapply · RecoverJournal                                 │
│             StateStore: applied.json · journal/pending.json · history.jsonl           │
│             SnapshotService · RestorePoint (WMI SystemRestore)                        │
│ Services    ServiceManager → generated tweaks "svc:<name>:<startType>"                │
│ Startup     StartupManager → generated tweaks "startup:<b64(approvedKey|name|state)>" │
│ Cleanup     CleanupEngine (categories, scan, safe delete)                             │
│ Platform    ISystemAccess (registry + service start types) · LiveSystemAccess · Elevation │
└───────────────────────────────────────────────────────────────────────────────────────┘
```

## Key ideas

**Declarative tweaks.** A tweak is data: a list of registry or service actions. Snapshot, apply, verify and
restore are derived from the action type, so every tweak gets the same safety guarantees and there is no
per-tweak script to audit.

**One engine for everything that changes state.** Services and startup entries become generated tweaks with
stable IDs, so they share original-value capture, conflict detection (two changes to the same target are
blocked), the journal, history and the Restore Center. `TweakEngine.Resolver` rebuilds their definitions
from the ID after a restart.

**Capability detection.** Requirements check builds, CPU/GPU vendor, service existence and registry keys.
A key's existence never makes a tweak compatible on its own; it only gates "Not detected".

**Journal before change.** `PendingJournal` with all captured originals is written atomically before the first
write and deleted after verification. On start, a leftover journal is reported and can be rolled back.

**Testability.** `ISystemAccess` is the only seam to the live system. Unit tests use an in-memory fake; live
tests use a throwaway `HKCU\Software\OUROBOROS_Tests` key.

## Data locations

`%LocalAppData%\OUROBOROS\` — applied.json, journal\pending.json, history.jsonl, snapshots\*.json, logs\, settings.json.

## Elevation

Manifest `asInvoker`. `Changes.EnsureAdmin` offers to relaunch elevated (`runas`) when a change needs it.
The same user's `%LocalAppData%` is used elevated and non-elevated.
