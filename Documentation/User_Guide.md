# User Guide

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/User_Guide.md)

## How OUROBOROS works

1. At start it detects your hardware and Windows installation (a few seconds; nothing is changed).
2. Each optimization is checked against your PC and gets a compatibility state.
3. You read what an optimization does and apply it individually, or select several and preview them.
4. Before changing anything, OUROBOROS writes a journal and records the original value of every setting the
   change touches. After the change it reads the values back to verify them. If verification fails, every
   part of the change is rolled back.
5. The Restore Center undoes any change using the recorded originals.

## Compatibility states

| State | Meaning |
| --- | --- |
| Compatible | All requirements are met. Compatible does not mean it improves performance. |
| Hardware specific | Applies only because your CPU or GPU vendor matches. |
| Experimental | Can be applied, but there is no proof that it helps. |
| Unsupported | Your Windows build or processor is not supported by this change. |
| Not detected | A required service, component or device does not exist on this PC. |
| Blocked by dependency | Another optimization must be applied first. |
| Blocked by conflict | Another applied optimization changes the same setting or is incompatible. |

"Already set" means your PC already has the target value; there is nothing to apply.

## Evidence classes

| Class | Meaning |
| --- | --- |
| Performance verified | Measured, repeatable improvement in the OUROBOROS lab on the hardware shown. |
| Hardware specific | Useful only on specific hardware. |
| Conditional | Helps in specific situations, no universal benefit. |
| Experimental | Not enough evidence. |
| No measurable benefit | Tested; nothing statistically meaningful was found. |
| Not recommended | Caused instability, regressions or unacceptable risk. |
| No performance claim | Privacy, security or quality-of-life setting. |

## Pages

The side bar has six groups: **Home**, **System**, **Performance**, **Devices**, **Tools** and **Manage**. Click
a group to unfold its pages right below it. The flag at the bottom of the side bar opens the list of languages.

- **Search** (Ctrl+F), at the top of the side bar, finds any page or option. Enter opens the first result.
- **Favorites**: the pin on a page row, or its right-click menu, keeps the page at the top.
- **Undo** appears at the bottom for a few seconds after you apply something. Later, use *Revert* on the card or the Restore Center.
- **All / Available / Applied** filter the pages with many options.
- **Icon next to the clock**: off by default, in *Settings*. With it on, closing the window keeps OUROBOROS there; use *Exit* in its menu to close it.

**Dashboard** — *PC check* points out what usually holds a PC back (monitor below its highest refresh rate, a single memory
stick, a slow network cable, an almost full disk). Below it: the optimization score (share of recommended changes already in place), junk files, drivers to
check, applied changes, and the one-click presets:

- **Basic**: safe everyday changes (privacy, debloat, mouse and display).
- **Balanced**: Basic plus game, network and disk settings that suit most PCs.
- **Extreme**: everything that fits this PC, including experimental changes. Test your games after.

Presets show a preview of every change first, create the restore point and snapshot like any other change, and
never touch Defender, Firewall or Windows Update. Each change of a preset can be undone on its own.

**Hardware** — everything detected, by section. *Refresh* reads it again and *Copy report* copies it as text. Mouse polling rate is not
exposed by Windows, so it is not shown as if it were.

**Windows / Privacy / Visual Effects / CPU & Power / Gaming / Storage & Memory** —
optimizations by category. Tweaks measured in the OUROBOROS lab show the result and the hardware used. Hover the
icons on a card for the anti-cheat notice, the restart notice and other cautions, and the text for possible
disadvantages. When a change waits for a restart, a bar at the top of the window says so. *Switch* reverts an option that
conflicts and applies this one. Unsupported items are hidden; *Not available* on the *Tweak Database* page lists them.

**GPU** — graphics scheduling and NVIDIA driver settings. NVIDIA settings go to the global profile used by NVIDIA
Control Panel; per-game profiles still override them. Restore returns the previous value, or the driver default.
AMD and Intel drivers have no public API for global settings, so OUROBOROS does not change them.

**Keyboard** — the drawn keyboard follows your keys. The gear on the two key repeat options sets the delay and the speed,
and the field at the top measures the repeat Windows really uses: click it and hold a key. The Filter, Sticky and Toggle
Keys options only remove the accidental keyboard shortcuts.

**Mouse** — the drawn mouse follows your clicks, wheel and side buttons. Games using raw input are not affected by pointer
speed or acceleration. On every page, the side buttons of the mouse go back and forward through the pages you visited.

**USB & HID** — USB selective suspend on the active power plan, and one item per connected USB input device to clear
"Allow the computer to turn off this device to save power". Device changes apply after reconnecting or restarting.

**Network** — tools that find the cause of lag. The tests change nothing in Windows.
- *Diagnose connection* measures ping, jitter and loss to your router, the internet and the nearest Counter-Strike 2
  servers, and names the likely cause. Save it as "before", change one thing, and diagnose again to compare.
- *Test with the connection in use* takes 60 seconds. Run a speed test or a big download when asked.
- *Compare DNS* times your DNS and three others. It affects how fast sites open, not your ping in a match.
- *See the route* lists the routers up to the game server, to send to your provider.
- *Backup and reset* saves DNS and network card options and restores them. The reset itself is done by Windows.

Below the tools, one item per power-saving property your adapter driver offers, plus repairs when an option was moved
away from its default. Wi-Fi and Bluetooth can be disabled
only while an Ethernet connection is active.

**Display** — shown only when a display runs below its highest refresh rate at the current resolution. If the screen
goes black (cable or port cannot carry the rate), wait 15 seconds or restart; then restore the change.

**Drivers** — how old the graphics, network, audio and storage controller drivers are, with links to Windows
Update and the NVIDIA or AMD download page. OUROBOROS does not look drivers up online.

**Services** — only services that are safe to turn off. *Turn off* disables a service; *Only when needed* sets
it to start on demand. Services with side effects ask first. Protected services never appear. Changes are undone
from the Restore Center.

**Startup** — programs that start at sign-in. *Disable* uses the same flag as Task Manager, so the entry is kept.
Security software is marked and asks for confirmation.

**Apps** — preinstalled apps you can remove for your account. What the app saved is deleted; the app itself can be
installed again from the same page.

**Cleanup** — tick categories, press *Scan selected*, open *Inspect files* to untick files or exclude folders,
then *Delete previewed files*. Only previewed files are deleted. Files changed in the last 24 hours are skipped
in temp folders. Shader caches cause some stutter the first time a game runs after cleaning. *Add custom folder*
refuses Windows, Program Files, your profile, Documents and drive roots.

**Tweak Database** — all optimizations with their evidence and compatibility.

**Profiles** — save the applied tweaks to a file and open it on another PC or after reinstalling Windows. You see what
would change before pressing *Apply*.

**Restore Center** — applied changes (restore one, a selection or all), snapshots (take, compare, restore values,
export, import), System Restore point, and history.

**Settings** — restore point and snapshot before changes, language, app data folder.

## Reverted by Windows

Windows updates sometimes reset settings. On every start OUROBOROS checks that applied changes are still in
place. If one is not, it shows "Reverted by Windows — reapply?". Nothing is reapplied unless you press
*Reapply*.

## Interrupted changes

If OUROBOROS is stopped during a change (crash, power loss), the journal is still on disk. On the next start
OUROBOROS tells you and offers to restore the values recorded before that change.

## What restoration can and cannot do

- It restores exactly the values OUROBOROS recorded, including deleting values that did not exist before.
- It cannot undo changes made by other tools or by you outside OUROBOROS.
- A snapshot is not a system image. For large changes, keep the System Restore point option on.

## Uninstalling

The uninstaller asks whether to restore every applied change first, and whether to delete the app data in
`%LocalAppData%\OUROBOROS`. If you keep the data, reinstalling OUROBOROS lets you restore later.
