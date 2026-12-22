# Known Issues and Limitations

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/Known_Issues.md)

## v0.5.0

- **Standard accounts:** changes made for another signed-in person are listed only when OUROBOROS runs for that person
  again. Checked with automated tests, not yet with two real accounts.
- **Web search on Windows 11 26H2:** the settings OUROBOROS writes may have no effect there.
- **Click to Do, Paint, Notepad and Edge AI:** follow Microsoft's documentation; the effect was not seen on a PC with those features.
- **Laptops:** detection uses what the maker declares in the firmware.

## v0.4.1

- **Network adapter options** are tied to the driver's slot number. If the adapter is replaced before restoring, the
  original values may go to the new one.

## v0.3.1

- No new known issues. The 0.3.0 start-up failure without administrator rights ("Requested registry access is not
  allowed") is fixed; see the CHANGELOG.

## v0.3.0

- **Fixed in 0.3.1:** OUROBOROS did not start without administrator rights when Windows had a registry key under
  `HKLM\SOFTWARE\Policies\Microsoft` that only administrators can read (for example `Windows\IPSec\Policy`).
  Workaround: run it as administrator.

- **Lab results** come from one PC (Intel Core i3-9100F, GeForce GTX 1650, Windows 10 LTSC) and a few runs per
  setting in CS2. They show what happened there, not what will happen on every PC.
- **Boot timer tweaks** (bcdedit) are offered by hand only; they are never part of a preset until lab tests cover them.
- **Translation:** service names and descriptions that come from Windows itself appear in the language of your
  Windows.
- **Driver age** is an indicator only; OUROBOROS does not check vendor websites for newer versions.

## v0.2.0

- **Display refresh change** was not exercised on the lab PC (its display already runs at its maximum). The code
  path is unit tested; the change is reversible from the Restore Center.
- **Wi-Fi/Bluetooth disable** was not exercised on the lab PC (no Wi-Fi or Bluetooth adapter present).
- **NVIDIA:** older drivers use a smaller NVAPI settings structure; OUROBOROS detects the one the driver accepts.
  Per-game profiles in NVIDIA Control Panel override global settings.
- **AMD and Intel GPU settings** are guidance only (no public API for global driver settings).
- **Network adapter properties** apply after the adapter restarts (reboot or disable/enable).
- **Power plan settings** change the active plan only. Switching plans keeps the other plan's values.
- **Not yet implemented:** DNS selection, Windows 11 windowed-game optimizations, per-game NVIDIA profiles.

## v0.1.0

- **Not yet implemented** (planned): benchmark
  results, game profiles and Dynamic Game Mode (v0.3); automatic optimization, performance profiles, BIOS
  assistant and advanced diagnostics (v0.4).
- **Evidence:** no tweak is *Performance verified* yet. Lab benchmarks are scheduled for v0.3. Experimental and
  Conditional labels are honest placeholders, not results.
- **Startup manager** covers Run keys and Startup folders only. Logon scheduled tasks and services that start
  programs are not listed. Startup impact is not shown (Windows does not expose it reliably).
- **Snapshots** cover settings OUROBOROS knows (all tweak targets and all service start types). They are not a
  system image.
- **Restore points:** Windows skips restore point creation if one was made in the last 24 hours. OUROBOROS reports
  this instead of changing the frequency limit.
- **HKCU and multiple accounts:** per-user changes are recorded for the account that made them. Restore them
  from that account.
- **Silent uninstall** does not restore changes (no questions can be asked). Run `OUROBOROS.exe --restore-all`
  first when uninstalling silently.
- **Hardware details not exposed by Windows** are labeled as such: mouse polling rate, VRR/G-SYNC/FreeSync
  state, SMT capability vs. activity on CPUs without it.
- **Releases are unsigned**; SmartScreen warns on first run.
- **Power cut right after undoing a boot tweak:** Windows delays writing the boot configuration file, even when asked.
  If power fails before that, the boot value can come back while OUROBOROS no longer lists it as applied. A normal
  restart is safe. All registry, service and power plan values are written before their originals are forgotten.
- **Network tools:** tested on one wired connection. Wi-Fi, IPv6, VPN and other network card brands are not tested. A
  router or server that ignores ping cannot be measured.
- Tested on one physical PC (Intel Core i3-9100F, GeForce GTX 1650; modified Windows 10 and 11 builds) and, in virtual
  machines, on original Windows 10 22H2 (19045) and Windows 11 26H2 (26300), Enterprise Evaluation. AMD CPUs/GPUs, Intel
  GPUs, laptops, Wi-Fi adapters and standard accounts are not yet tested on real hardware.
