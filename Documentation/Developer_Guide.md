# Developer Guide

## Layout

```
src/Ouroboros.Core      Engine, detection, tweak database, services, startup, cleanup (no UI)
  Data/Tweaks/*.json    Tweak database (embedded resources)
  Data/services.json    Service knowledge base
src/Ouroboros.App       WPF desktop app (OUROBOROS.exe) and CLI
tests/Ouroboros.Core.Tests  xUnit tests (fake system + live HKCU test key)
installer/OUROBOROS.iss Inno Setup script
tools/IconGen           Renders the icon set
tools/gen-optimization-guide.ps1  Regenerates Documentation/Optimization_Guide.md
build.ps1               Test, publish, installer, SHA-256
```

See [Architecture](../Development/Architecture.md) for how the pieces fit.

## Build and run

```powershell
dotnet build
dotnet test
dotnet run --project src/Ouroboros.App
./build.ps1          # needs Inno Setup 6
```

`OUROBOROS.exe --capture <dir>` renders every page to PNG (used for README screenshots).

## Adding a tweak

Add an object to the right file in `src/Ouroboros.Core/Data/Tweaks/`:

```json
{
  "id": "area.short-name",
  "name": "Imperative, plain English",
  "category": "Windows",
  "description": "One sentence a non-expert understands.",
  "technical": "Exact registry paths / services and values, and when they take effect.",
  "benefits": "", "drawbacks": "",
  "risk": "Low",
  "evidence": "Experimental",
  "requiresAdmin": true, "requiresRestart": false,
  "requires": { "minBuild": 19041, "gpuVendors": ["NVIDIA"], "services": ["X"] },
  "dependsOn": [], "conflictsWith": [], "references": ["https://..."],
  "actions": [
    { "type": "Registry", "path": "HKLM\\SOFTWARE\\...", "name": "Value", "kind": "DWord", "value": 1 },
    { "type": "Service", "service": "Name", "startType": "Manual" }
  ]
}
```

Rules (enforced by `TweakRepository.Validate` and the tests):

- Only `HKLM\` and `HKCU\` paths. Kinds: DWord, QWord, String, ExpandString, MultiString, Binary, Delete.
- HKCU-only tweaks set `"requiresAdmin": false`.
- `PerformanceVerified` requires references and lab data in `Lab/Benchmark_Results.md`.
- Security-related tweaks set `securityWarning`; anti-cheat-relevant ones set `antiCheatNote`.
- Never add a tweak because another tool has it. Explain the mechanism and cite a primary source.

Then run `tools/gen-optimization-guide.ps1` and `dotnet test`.

To check what Windows itself uses before writing "default" in a text, run `OUROBOROS.exe --snapshot` on a clean
installation and compare it with the snapshot of the PC in question.

`optional: true` keeps a tweak out of every preset; `usesMoreBattery: true` keeps it from being recommended on laptops.
If a new version adds a setting to an existing tweak, people who applied the old one see *Update*.

## Texts and languages

Write interface texts as `L.S("English", "Português")`, or `L.S($"{n} changes applied", $"{n} alterações aplicadas")` with
values. Spanish, French and Russian are in `src/Ouroboros.App/Assets/lang`, by the English text; a value is `{0}`, `{1}`…
`patterns` holds the messages that the engine builds. A new text needs a line in the three files, and a test fails until it
has one. When one English word has two translations, the key is `English|Português`. A new language is a new file plus a line
in `L.Languages` and a flag in `LanguagePicker`.

## Engine guarantees (tested)

- Originals are captured before any write; a journal is on disk while a change runs.
- Writes are verified by reading back; failure rolls back every action of that tweak.
- Two tweaks writing the same value cannot both be applied.
- Restore order is reverse apply order; dependents block restoring their dependency.

## Release

1. Bump `<Version>` in `Directory.Build.props`, update `CHANGELOG.md`.
2. Commit, tag `vX.Y.Z`, push the tag. GitHub Actions builds the installer from source and attaches it and
   its `.sha256` to the release.
