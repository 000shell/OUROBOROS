# User Guide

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

**Dashboard** — your system, applied changes, changes reverted by Windows, and signs of a modified Windows.

**Hardware** — everything detected, by section. *Copy report* copies it as text. Mouse polling rate is not
exposed by Windows, so it is not shown as if it were.

**Windows / Privacy / Security & Updates / CPU & Power / Gaming** — optimizations by category. Unsupported items
are hidden; tick *Show unsupported* to see them with the reason. Security controls show a red warning and ask
for confirmation every time.

**GPU** — graphics scheduling and NVIDIA driver settings. NVIDIA settings go to the global profile used by NVIDIA
Control Panel; per-game profiles still override them. Restore returns the previous value, or the driver default.
AMD and Intel get written guidance because their drivers have no public API for global settings.

**Mouse & Keyboard** — changes take effect immediately. Games using raw input are not affected by pointer speed or
acceleration. The Filter/Sticky/Toggle Keys items only remove the accidental keyboard shortcuts and ask first.

**USB & HID** — USB selective suspend on the active power plan, and one item per connected USB input device to clear
"Allow the computer to turn off this device to save power". Device changes apply after reconnecting or restarting.

**Network** — one item per power-saving property your adapter driver offers. Wi-Fi and Bluetooth can be disabled
only while an Ethernet connection is active.

**Display** — shown only when a display runs below its highest refresh rate at the current resolution. If the screen
goes black (cable or port cannot carry the rate), wait 15 seconds or restart; then restore the change.

**Services** — every service, one at a time. *Change start type…* shows the purpose and side effects before you
choose. Protected services (needed by Windows or its security) cannot be disabled. Services changed by
OUROBOROS show *Restore original*.

**Startup** — programs that start at sign-in. *Disable* uses the same flag as Task Manager, so the entry is kept.
Security software is marked and asks for confirmation.

**Cleanup** — tick categories, press *Scan selected*, open *Inspect files* to untick files or exclude folders,
then *Delete previewed files*. Only previewed files are deleted. Files changed in the last 24 hours are skipped
in temp folders. Shader caches cause some stutter the first time a game runs after cleaning. *Add custom folder*
refuses Windows, Program Files, your profile, Documents and drive roots.

**Tweak Database** — all optimizations with their evidence and compatibility.

**Restore Center** — applied changes (restore one, a selection or all), snapshots (take, compare, restore values,
export, import), System Restore point, and history.

**Settings** — restore point and snapshot before changes, app data folder.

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
