# Installation Guide

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/Installation_Guide.md)

## Requirements

- Windows 10 version 1809 (build 17763) or newer, or Windows 11.
- 64-bit (x64) Windows. ARM64 and 32-bit Windows are not supported; the installer refuses them.
- Nothing else. The .NET runtime is included in the installer.
- About 200 MB of free disk space.
- Administrator rights to install.

## Install

1. Download `OUROBOROS-Setup-<version>.exe` and `OUROBOROS-Setup-<version>.exe.sha256` from the GitHub Releases page.
2. Verify the hash in PowerShell:
   ```powershell
   Get-FileHash .\OUROBOROS-Setup-<version>.exe -Algorithm SHA256
   ```
   The hash must match the `.sha256` file exactly.
3. Run the installer. SmartScreen may warn because the file is not code-signed: *More info → Run anyway*.
4. OUROBOROS is installed to `C:\Program Files\OUROBOROS` with a Start menu shortcut (desktop shortcut optional).

Silent install: `OUROBOROS-Setup-<version>.exe /VERYSILENT /SUPPRESSMSGBOXES`.

## Upgrade

Run the newer installer. It replaces the program files and keeps `%LocalAppData%\OUROBOROS`, so applied changes,
snapshots and history stay available.

## Uninstall

Settings → Apps → OUROBOROS → Uninstall (or the Start menu). The uninstaller asks:

1. **Restore every change OUROBOROS applied?** Yes runs `OUROBOROS.exe --restore-all` before removing the files.
2. **Delete OUROBOROS data?** Removes `%LocalAppData%\OUROBOROS` (snapshots, history, logs, settings).

A silent uninstall (`/VERYSILENT`) asks nothing: it restores nothing and keeps the data.

Note: per-user settings (HKCU) are restored for the account that runs the uninstaller. If you applied changes
from one Windows account and uninstall from another, sign in to the first account and use the Restore Center
before uninstalling.
