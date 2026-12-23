# Changelog

**English** | [Português (Brasil)](CHANGELOG.pt-BR.md)

All notable changes. Versions follow [Semantic Versioning](https://semver.org/).

## [0.10.1] - 2026-12-23

### Changed
- Recommendations are stricter. An option that uses more power, only fixes a specific problem, is a matter of taste or turns off something people use is now optional: it has no star and no preset applies it. This covers USB power, power throttling, SysMain, fast startup, game recording, widgets, notifications and others.
- "Keep your mouse always awake" is now "Keep USB power on for your mouse", because that is all it does. A wireless mouse still sleeps by its own timer.
- Optional cards show an icon with what changes for you before you apply them.
- Services: only the ones worth changing have an orange button, and the page no longer suggests that they free the PC for games.
- NVIDIA low latency moved to the Extreme preset, because it can lower FPS when the processor is the limit.

### Fixed
- "Block promoted apps" was offered on Windows Home and Pro, which ignore it.
- "Disable the old Copilot" was offered on Windows 11 24H2 and newer, which no longer have that sidebar.
- The Wi-Fi service could be turned off when Wi-Fi was the only connection.
- Missing warnings for fingerprint sign-in, location, Game Bar recording and Xbox multiplayer services.

## [0.10.0] - 2026-12-23

### Added
- Spanish, French and Russian interface, next to English and Portuguese. The language button at the bottom of the side menu opens a list with the flag, the language and the country. The first run and Settings use the same list.
- PC check on the Dashboard: warns when a monitor runs below its maximum rate, when there is only one memory stick, when the network cable is slower than the card and when the Windows disk is almost full. It changes nothing.

### Changed
- The "To apply" filter is now "Available", and the counters in the side menu are gray: nothing is missing if you leave an option off.
- Pages with many options open faster: the first screen shows at once and the rest is added right after.

### Fixed
- The history of the Restore Center showed internal names, such as "windows-default".
- The list shown before applying several changes, and some values of the Hardware page, were in English in every language.
- The Hardware page listed the internal network filters of Windows as if they were network cards.
- **Use default** leaves empty the promotion settings that a clean Windows leaves empty.
- Sizes and speeds use the decimal comma in the languages that write it.
- "Disable background recording" no longer shows a gain in FPS: the first measurement was at the edge of the noise and a new one, with nothing being recorded, found no difference.

## [0.9.0] - 2026-12-23

### Added
- Search at the top of the side menu (Ctrl+F): finds any page or option and opens it on its card.
- "Undo" for a few seconds after applying an option, a switch or a whole preset.
- Filter on long pages: All, To apply and Applied. The Tweak Database also lists what is not available on this PC.
- Favorites: pin a page to the top of the menu with the pin on its row or the right mouse button.
- First run: three short screens with the language, a preset and how to revert.
- Optional icon next to the clock, off by default: opens the program, opens Cleanup and tells whether a restart is pending.

### Changed
- OUROBOROS opens on the last page, with the same size and on the same monitor.
- The search box of the Tweak Database gave way to the search in the menu.

### Fixed
- A change could fail with "Access to the path is denied" when another program, such as an antivirus, held the list of changes for a moment. OUROBOROS now tries again.

## [0.8.3] - 2026-12-23

### Added
- "Use default" on options that were already active before OUROBOROS: puts the value of a clean Windows. It appears only where that value is known, and Apply turns the option on again.

### Fixed
- An option whose recorded value was already the same showed "Applied" with a Revert button that changed nothing. It now shows "Already active" and no longer counts as a change in the Restore Center.

## [0.8.2] - 2026-12-23

### Changed
- More compact interface: smaller window, side menu, cards and home page.
- The drawn keyboard and mouse take less room, so more options fit on the screen.

## [0.8.1] - 2026-12-23

### Changed
- The side menu is wider and shows the pages of the open group right below its name, instead of small tabs at the top.
- Every page opens with the same short transition.
- Larger sliders for key repeat, with the value in large type and buttons to go one step at a time.
- The animation of Advanced key repeat shows light running out from the key instead of flying letters.

## [0.8.0] - 2026-12-23

### Added
- New interface: options are cards in two columns with a name, one short line, Apply and Revert.
- Keyboard and Mouse pages with a drawn keyboard and mouse that follow the real ones. Each keyboard option plays its own animation.
- A gear on both key repeat options to choose the delay and the speed, and a field that measures the real repeat.
- A bar at the top of the window while a change waits for a restart, with a button to restart.
- Switch: reverts the option that conflicts and applies the chosen one in a single step.
- The side buttons of the mouse go back and forward through the pages.
- A setting to turn off animations and smooth scrolling.

### Changed
- Orange and neutral greys replace the green theme.
- Shorter names and descriptions for every option. Disadvantages, anti-cheat and restart notices are shown on hover.
- Smooth scrolling is faster.
- The Info window, the written notes on each page and the "No FPS gain" label were removed.

### Fixed
- On a PC without any change, "Disable telemetry service" was blocked until another option was applied, so "Apply recommended" stopped short of 100%.

## [0.7.0] - 2026-12-23

### Added
- Key repeat faster than Windows allows, through Filter Keys. Optional.
- Keep USB 3 connections at full power, for USB 3 devices that drop out. Optional.
- Repair for the Windows clock source. It appears only when another program forced the slow debugging clock (HPET).

## [0.6.0] - 2026-12-22

### Added
- Network diagnosis: ping, jitter and loss to your router, the internet and the nearest Counter-Strike 2 servers, with the likely cause and what to do about it.
- Before and after: keeps one test and compares it with the next. A change inside normal variation is reported as "no clear difference".
- Test with the connection in use: shows whether ping rises or packets are lost while something downloads or uploads.
- DNS comparison between your current service, Cloudflare, Google and Quad9. Changing it is optional and can be undone.
- Route to the nearest game server, ready to copy for your provider.
- Backup and restore of DNS, network card options and TCP auto-tuning. The Windows network reset opens only after a backup.
- Repairs for network card options and TCP auto-tuning that another program moved away from their defaults. They appear only when needed.

### Changed
- The old connection test and the DNS cache button are now part of these tools.

## [0.5.2] - 2026-12-22

### Added
- Guides in Portuguese. The Documentation page opens the guides in the language of the program.
- README and changelog in English and Portuguese.

## [0.5.1] - 2026-12-22

### Fixed
- The Dashboard updates its score, presets and counts as soon as a change is applied or undone.
- Cleanup measures again after deleting, instead of showing zero when files in use were skipped, and its size is no longer fixed for the whole session.
- Drivers and Hardware have a Refresh button and no longer keep what was read when the program opened.
- Restore Center no longer keeps restored changes selected.

## [0.5.0] - 2026-12-22

### Added
- Apps page: removes preinstalled apps from a fixed list, for the current user, and installs them again.
- Profiles page: saves the applied tweaks to a file and repeats them elsewhere, with a preview.
- Seven optional tweaks: Start "Recommended", location, Click to Do, AI in Paint, Notepad and Edge, long file paths. No preset applies them.
- Laptop detection: tweaks that use more battery are not recommended there.
- Links to the official source of each setting, where the maker documents it.
- "Update" on tweaks applied by an older version that now change more settings.
- Privacy and safety document, in English and Portuguese.

### Fixed
- Started from a standard account with an administrator's password, per-user settings now go to the person signed in.
- "Stop Store apps from running in the background" also sets the policy Windows 11 needs. It is now optional: it silences apps such as WhatsApp.
- "Turn off web results in Start search" also sets the documented policy, and says that Windows 11 26H2 can ignore it.
- The Copilot tweak says that it controls only the old sidebar.
- The text services used for typing on Windows 11 are recognized and no longer offered for turning off.
- Settings said OUROBOROS never uses the network; the ping test does.

### Removed
- "Give the active program more processor time": it writes what Windows already uses, and showed no difference in CS2. If applied, Restore Center still undoes it.

## [0.4.1] - 2026-12-22

### Removed
- Defender, firewall and Windows Update controls. If an older version applied one, Restore Center still undoes it.

### Fixed
- Two OUROBOROS windows could overwrite each other's record of applied changes. There is now one window, and every change re-reads the record first.
- A damaged settings, journal or applied.json file no longer stops the app; the previous copy is used.
- A driver or bcdedit error no longer breaks the start page.
- Boot tweaks whose value was lost in a power cut can be restored; they stayed listed as applied forever.
- Creating a restore point no longer freezes the window.
- A power cut right after an undo could bring the changed values back while OUROBOROS had already forgotten the originals. Undone values are now on disk first.
- "Restore everything", interrupted-change and several error messages were not translated to Portuguese.
- The window no longer opens larger than the screen on small or scaled displays.
- Owner names such as "James" are no longer reported as a modified Windows.
- Temporary file cleanup skips TEMP when it points to a drive root or a user folder, and keeps new empty folders.
- Display details appear on virtual machines and laptops that do not report monitor data.
- An unplugged device is no longer listed as "Reverted by Windows".
- Imported snapshots can change only settings OUROBOROS knows.
- --restore reports ids that are not applied.

### Added
- Warning when OUROBOROS runs under a different user than the one signed in.

## [0.4.0] - 2026-12-22

### Added
- 24 tweaks for privacy, Windows annoyances, notifications, drivers, maintenance, audio, keyboard hotkeys and disk sleep.
- Every tweak shows its FPS effect: the measured value, "No FPS gain" or "FPS: not measured".
- ⚠ on the anti-cheat badge, now also on the boot tweaks.
- Database check that rejects two tweaks doing the same thing, and a test that applies and restores every built-in tweak.

### Tested and left out
- Core parking off: no measurable difference in CS2 (5 runs each).
- Global timer resolution requests: no measurable difference in CS2 (5 runs each, one restart per run).
- MSI mode on audio controllers: no measurable difference in CS2 (5 runs each, one restart per run).
- Optimizations for windowed games: the registry value did not change the presentation mode of a test program.

## [0.3.2] - 2026-12-17

### Changed
- OUROBOROS now always starts as administrator (manifest `requireAdministrator`): from the shortcut, the Start
  menu and right after installation. Machine-wide changes apply without restarting the app. Windows shows the UAC
  prompt at start, as for any admin tool.
- Shorter start-up error dialog: without admin rights it shows only the title with **Restart as administrator**
  and **Cancel**. As administrator it shows the error message. Details stay in the log.

## [0.3.1] - 2026-12-17

Fix for "OUROBOROS could not start: Requested registry access is not allowed".

### Fixed
- OUROBOROS could not start without administrator rights on PCs where
  `HKLM\SOFTWARE\Policies\Microsoft\Windows\IPSec\Policy` exists. Stock Windows creates that key and only SYSTEM
  and administrators can read it. Windows detection counted every policy value below
  `HKLM\SOFTWARE\Policies\Microsoft`, hit the protected key and stopped the whole start-up. It went unnoticed on
  PCs with UAC turned off, where every program runs as administrator. Detection now skips keys it cannot read,
  and every registry read in `WindowsDetector` goes through one helper that treats an unreadable key as missing.

### Changed
- The start-up error dialog now explains what to do: it says that nothing was changed, offers
  **Restart as administrator** when OUROBOROS is not elevated, and shows the path of the log to attach to a bug
  report. English and Portuguese.

### Tests
- New live registry test: a key the current user is denied is skipped by `TryOpen` and `CountValues` instead of
  throwing.

## [0.3.0] - 2026-12-17

Presets, Portuguese, lab results and a new interface.

### Added
- One-click presets on the Dashboard: **Basic** (safe everyday changes), **Balanced** (Basic plus game and driver
  settings that help on most PCs) and **Extreme** (everything that fits this PC, including experimental changes).
  Presets are built only from the tweak database, show a preview first and never include security controls,
  anti-cheat sensitive changes, either-or pairs or radio shutdowns.
- Optimization score on the Dashboard (share of recommended changes already in place) and a hint per category.
- 23 new tweaks (67 in total) in five new database files: boot timer settings (bcdedit), network throttling and
  Delivery Optimization, storage and memory (last-access time, 8.3 names, prefetch, paging executive), system
  (MMCSS Games profile, Game Bar tips and controller button, startup delay, hover time, Mouse Keys, High Contrast
  and Narrator shortcuts) and visual effects (transparency, window and taskbar animations, icon shadows, Peek,
  wallpaper quality).
- Lab results shown on tweaks that were measured: CS2 on Dust2, Intel Core i3-9100F + GeForce GTX 1650, December
  2026. Hardware-accelerated GPU scheduling off cost 10% average FPS and 17% of the 1% low; Game Mode off cost
  4.5%; fullscreen optimizations off lowered the 1% low from 136 to 119 FPS; Game DVR off gained about 3% (at the
  edge of the noise); priority separation and transparency showed no difference. Tweaks measured worse are kept
  out of presets. These are a few runs on one PC, not universal results.
- Portuguese (Brazil) interface: EN/PT switch in the side bar and in Settings. Every page, dialog, tweak text,
  service description, error message and the text box menu is translated.
- Drivers page: driver age for graphics, network, audio and storage controllers, a warning for the generic
  Microsoft display driver, and links to Windows Update and the NVIDIA or AMD download page. No internet lookup.
- Internet panel on the Network page: latency test and DNS cache flush.
- 18 more services in the knowledge base (73 in total).
- Animations: page sections slide in one after another, page titles come into focus, buttons sink while pressed,
  cards lift on hover, details unfold, dialogs pop in and the score counts up. They follow the Windows
  "Show animations" setting.

### Changed
- New interface: graphite palette with a jade accent, Segoe UI, a side bar of six groups (Home, System,
  Performance, Devices, Tools, Manage) that open as rows of tabs, rounder corners and monochrome icons.
- Tweak names and summaries rewritten in plain language; the technical name is still shown in the details.
- Services page lists only services that can be turned off safely, sorted with the ones that can still be turned off first,
  with "Turn off" or "Only when needed" and a confirmation when the service has side effects.
- File list and snapshot comparison windows use the dark theme, close with Esc and have translated titles.
- Dates follow the interface language.

### Fixed
- Per-user services (for example `BcastDVRUserService_4222e`) failed to change with "The parameter is incorrect".
  Changes now go to the service template, which is the only one Windows accepts.
- The text box right-click menu was white with light grey shortcuts.
- Error messages from failed changes were shown in English in the Portuguese interface.
- `--capture` stopped on a hidden dialog when a page failed; it now writes `_error.txt` and exits.

### Removed
- Start-up intro animation and the snake logo; the app opens directly on the Dashboard.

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
