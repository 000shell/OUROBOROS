# TODO

## v0.2.0
- [ ] Action type `PowerSetting` (powercfg GUIDs, AC/DC) and `DeviceProperty` (per-device registry under Enum, e.g. USB selective suspend, MSI mode view).
- [ ] GPU page: vendor-gated tweaks (NVIDIA: HAGS, shader cache size via driver key where documented, low-latency guidance; AMD; Intel). Never show other vendors' controls.
- [ ] Mouse & Keyboard: pointer precision (MouseSpeed/Threshold1/2), pointer speed, keyboard repeat delay/rate (SystemParametersInfo + registry), FilterKeys/StickyKeys/ToggleKeys shortcuts — show exact effect, accessibility consent.
- [ ] USB & HID: selective suspend (power plan setting), per-device "allow the computer to turn off this device".
- [ ] Network: adapter power saving (Energy Efficient Ethernet, Green Ethernet via adapter advanced properties), Wi-Fi/Bluetooth disable only when Ethernet is active, DNS choice with explanation, no TCP myths.
- [ ] Display: refresh-rate mismatch fix (ChangeDisplaySettingsEx), windowed game optimizations (Win11), HAGS.
- [ ] Competitor research (private folder) → candidate tweaks with original implementations.

## v0.3.0
- [ ] Lab: restore point (frequency key temporarily 0, restored afterwards), baseline snapshot, Test_Environment.md.
- [ ] PresentMon capture harness, CS2 workshop benchmark map, 5+ runs per config, variance.
- [ ] Non-AI reboot runner (scheduled task, state file, Autologon via LSA secret, hard stop, cleanup).
- [ ] Results database embedded; impact badges (High/Medium/Low/None/Negative) with measured hardware.
- [ ] Game detection (Steam libraryfolders.vdf, Epic manifests, Riot), profiles, Dynamic Game Mode tray app with journal.

## v0.4.0
- [ ] Automatic optimization with preview; profiles + import/export; BIOS assistant; diagnostics.
