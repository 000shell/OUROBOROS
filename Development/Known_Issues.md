# Known Issues and Limitations

## v0.1.0

- **Not yet implemented** (planned): GPU, mouse/keyboard, USB/HID, network and display modules (v0.2); benchmark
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
- Tested on one physical PC (Windows 10 IoT Enterprise LTSC 2021, modified build, Intel Core i3-9100F,
  GeForce GTX 1650). Windows 11, AMD CPUs/GPUs and Intel GPUs are supported by the code paths but not yet
  tested on real hardware.
