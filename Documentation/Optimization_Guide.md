# Optimization Guide

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/Optimization_Guide.md)

Generated from the tweak database by `tools/gen-optimization-guide.ps1`. Do not edit by hand.

Before applying, OUROBOROS stores the original value of each setting (including "did not exist"), so Restore puts the exact previous state back.

**Evidence classes:** *Performance verified* = repeatable lab measurements on the stated hardware. *Conditional* = helps in specific situations. *Experimental* = not proven; lab testing decides. *No measurable benefit* = tested, nothing found. *Not recommended* = caused problems. *No performance claim* = privacy, security or quality-of-life setting.

## CPU & Power

### Constant system timer

`boot.dynamic-tick.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

To save power, Windows skips timer ticks when nothing is happening. This makes the timer tick at a steady rate all the time.

**What it changes:** Runs bcdedit /set {current} disabledynamictick yes. Undo deletes the value (bcdedit /deletevalue). Takes effect after a restart. Claimed to smooth frame pacing; results vary by hardware, so OUROBOROS lab results decide its class.

**Benefit:** May reduce small timing hiccups on some PCs.

**Drawbacks:** Slightly higher idle power use. Laptops lose a little battery time.

**Battery:** uses more power; not recommended on laptops.

> **⚠ Anti-cheat:** It changes how Windows starts and keeps time. We know of no ban for it, but anti-cheats such as FACEIT and Vanguard do not publish what they check. Restore it if a game refuses to start.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Core clock synchronization

`boot.tsc-sync.enhanced` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Each processor core has its own time counter. This tells Windows to use its stricter method to keep them aligned.

**What it changes:** Runs bcdedit /set {current} tscsyncpolicy enhanced (default: not set, which lets Windows choose). Undo deletes the value. Takes effect after a restart.

**Benefit:** May help timing on CPUs whose cores drift apart.

**Drawbacks:** Usually no difference on modern CPUs.

> **⚠ Anti-cheat:** It changes how Windows starts and keeps time. We know of no ban for it, but anti-cheats such as FACEIT and Vanguard do not publish what they check. Restore it if a game refuses to start.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Disable app preloading

`cpu.sysmain.disabled` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: yes

Stops the service that preloads frequently used apps into RAM.

**What it changes:** Sets the SysMain service start type to Disabled. On SSD systems the prefetch benefit is small; on HDD systems it speeds up app launches, so keep it there.

**Benefit:** Less background disk and memory activity, mostly right after boot.

**Drawbacks:** Apps can open slower, especially on hard drives. Memory compression management also stops.

**Optional:** no preset applies it.

### Disable file indexing

`cpu.search-indexer.disabled` | Evidence: **Conditional** | Risk: **Medium** | Admin: yes | Restart: yes

Stops the background indexer that catalogs files for fast search.

**What it changes:** Sets the WSearch service start type to Disabled. Indexing runs mostly when the PC is idle.

**Benefit:** No indexing bursts of disk and CPU activity.

**Drawbacks:** Start menu, Explorer and Outlook search become slow and less complete.

**Optional:** no preset applies it.

### Disable PCIe power saving

`cpu.pcie-aspm.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

PCI Express links (graphics card, NVMe drive, network card) stay in full-power state instead of entering low-power states when idle.

**What it changes:** Sets the active power plan setting Link State Power Management (subgroup 501a4d13-42af-4429-9fd1-a8218c268e20, setting ee12f906-d277-404b-b6da-e5fa1a576df5) to Off for plugged-in and battery. Waking a link takes microseconds; the gaming effect is usually not measurable.

**Benefit:** Removes link wake-up latency; can fix rare device dropouts on some boards.

**Drawbacks:** Higher idle power use.

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**References:** <https://learn.microsoft.com/windows-hardware/customize/power-settings/pci-express-settings-link-state-power-management>

### Motherboard clock

`boot.platform-tick.on` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Forces Windows to drive its timer from the motherboard's platform clock instead of the processor's own timer.

**What it changes:** Runs bcdedit /set {current} useplatformtick yes. Undo deletes the value. Takes effect after a restart. Results differ a lot between systems: on some it improves timer consistency, on others it raises latency.

**Benefit:** May make timing more consistent on some motherboards.

**Drawbacks:** Can make things worse on other systems. Test before keeping it.

> **⚠ Anti-cheat:** It changes how Windows starts and keeps time. We know of no ban for it, but anti-cheats such as FACEIT and Vanguard do not publish what they check. Restore it if a game refuses to start.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/devtest/bcdedit--set>

### Reduce background reserve

`cpu.mmcss.responsiveness` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

Lowers the share of CPU the multimedia scheduler (MMCSS) keeps for low-priority tasks.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\SystemResponsiveness = 10 (default 20). Values below 10 are treated as 20 by Windows, so 0 is not used. Only affects threads registered with MMCSS (audio, some games).

**Benefit:** Registered multimedia threads may get more CPU time.

**Drawbacks:** No proven gaming benefit; can starve background tasks under full load.

**References:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Unrestricted background apps

`cpu.power-throttling.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Stops Windows from running background processes on efficient, low-clock states.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling\PowerThrottlingOff = 1. Power throttling mostly acts on laptops running on battery or the Balanced plan; on a desktop with a high-performance plan it rarely engages.

**Benefit:** Background tools (voice chat, overlays) keep full clocks.

**Drawbacks:** Higher power use and heat on laptops.

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**Requires:** Windows build 16299+

## Gaming

### Block Game Bar on controller

`gaming.gamebar.controller-button-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

By default the Xbox button on a controller opens Game Bar on top of the game. This turns that off.

**What it changes:** Sets HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0.

**Benefit:** No accidental overlay in the middle of a match.

**Drawbacks:** Game Bar can still be opened with Win+G.

**Optional:** no preset applies it.

### Disable background recording

`gaming.game-dvr.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Turns off the Xbox Game Bar background recording that can capture the last minutes of gameplay.

**What it changes:** Sets HKCU\System\GameConfigStore\GameDVR_Enabled = 0 and the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR = 0. When background recording is active it costs GPU encoder time and some frames; when it is already off this changes nothing.

**Benefit:** No hidden video encoding while gaming.

**Drawbacks:** Game Bar can no longer record clips.

**Optional:** no preset applies it.

### Disable fullscreen optimizations

`gaming.fso.global-off` | Evidence: **Not recommended** | Risk: **Low** | Admin: no | Restart: no

Forces exclusive fullscreen behavior for DirectX games instead of Windows' optimized borderless presentation.

**What it changes:** Sets HKCU\System\GameConfigStore\GameDVR_FSEBehaviorMode = 2 and GameDVR_HonorUserFSEBehaviorMode = 1. Modern flip-model presentation usually matches exclusive fullscreen latency, so the effect depends on the game.

**Benefit:** Can fix stutter or alt-tab problems in some older DirectX 9/11 games.

**Drawbacks:** Slower alt-tab; overlays and HDR may behave differently.

**References:** <https://devblogs.microsoft.com/directx/demystifying-full-screen-optimizations/>

### Disable Game Bar tips

`gaming.gamebar.startup-tips-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off the small Game Bar panel that can appear when a game starts.

**What it changes:** Sets HKCU\Software\Microsoft\GameBar\ShowStartupPanel = 0.

**Benefit:** One less overlay popping up over the game.

**Drawbacks:** None of note.

### High multimedia priority

`gaming.mmcss.games-high` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Windows has a multimedia scheduler (MMCSS) with a "Games" profile. Games that register with it get boosted threads. This raises that profile from its default values.

**What it changes:** Under HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games sets Priority = 6 (default 2), Scheduling Category = "High" (default "Medium") and SFIO Priority = "High" (default "Normal"). Only threads that call AvSetMmThreadCharacteristics("Games") are affected; many games, CS2 included, may not register. Read when the Multimedia Class Scheduler service starts.

**Benefit:** Games that do use MMCSS can keep their threads ahead of background work.

**Drawbacks:** No effect for games that do not register with MMCSS.

**References:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Keep volume during calls

`gaming.audio-ducking.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows from lowering other sounds when it detects a voice call.

**What it changes:** Sets HKCU\Software\Microsoft\Multimedia\Audio\UserDuckingPreference = 3.

**Benefit:** Footsteps and game sounds keep the same volume with Discord open.

**Drawbacks:** Voices do not stand out by themselves during a call.

**References:** <https://learn.microsoft.com/windows/win32/coreaudio/stream-attenuation>

### Windows Game Mode

`gaming.game-mode.on` | Evidence: **Conditional** | Risk: **Low** | Admin: no | Restart: no

Windows gives the focused game priority and holds back Windows Update restarts and driver installs while it runs.

**What it changes:** Sets HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1 (the Settings > Gaming > Game Mode switch).

**Benefit:** Fewer background interruptions during play.

**Drawbacks:** Some users report frame-time changes on specific builds; test with your game.

**Requires:** Windows build 15063+

## GPU

### Classic GPU scheduling

`gpu.hags.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Windows schedules GPU work on the CPU, as before Windows 10 2004.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 1. Takes effect after restart.

**Benefit:** Can remove stutter in games or drivers that behave badly with HAGS.

**Drawbacks:** DLSS Frame Generation stops working.

**Requires:** Windows build 19041+; GPU: NVIDIA/AMD/Intel

**Conflicts with:** `gpu.hags.on`

**References:** <https://devblogs.microsoft.com/directx/hardware-accelerated-gpu-scheduling/>

### Fix multi-monitor flicker

`gpu.mpo.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: yes

Fixes flicker and stutter that some drivers show with multiplane overlays, mostly with several monitors or mixed refresh rates.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows\Dwm\OverlayTestMode = 5, the workaround published by NVIDIA support. The desktop compositor then stops using hardware overlay planes. Takes effect after restart.

**Benefit:** Removes MPO-related flicker, black flashes and desktop stutter when they occur.

**Drawbacks:** Slightly higher GPU work for windowed video and games on systems where MPO worked correctly. Only apply it if you see the problem.

**Optional:** no preset applies it.

**Requires:** GPU: NVIDIA/AMD/Intel

**References:** <https://nvidia.custhelp.com/app/answers/detail/a_id/5157>

### Hardware GPU scheduling

`gpu.hags.on` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Lets the graphics card manage its own memory and scheduling queue instead of Windows doing it on the CPU.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2 (the Settings > Display > Graphics switch). Needs Windows 10 2004 (build 19041) or newer and a WDDM 2.7 driver that supports it (NVIDIA GTX 10-series and newer, AMD RX 5000 and newer, Intel Arc). Takes effect after restart. Required for DLSS Frame Generation.

**Benefit:** Can lower CPU overhead and latency slightly on CPU-limited systems. Required for some features.

**Drawbacks:** Results vary by game and driver; some users see stutter with it on. Test both states.

**Requires:** Windows build 19041+; GPU: NVIDIA/AMD/Intel

**Conflicts with:** `gpu.hags.off`

**References:** <https://devblogs.microsoft.com/directx/hardware-accelerated-gpu-scheduling/>

### NVIDIA low latency

`nvidia.low-latency.on` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

Limits the number of frames the CPU prepares ahead of the GPU to one.

**What it changes:** Sets the global driver profile setting PRERENDERLIMIT (0x007BA09E) = 1, which NVIDIA Control Panel shows as Low Latency Mode "On". Games with NVIDIA Reflex (including Counter-Strike 2) override this with their own, better mechanism, so it only matters in games without Reflex.

**Benefit:** Lower input latency in GPU-bound games without Reflex.

**Drawbacks:** Can lower average FPS slightly in CPU-bound games.

**Requires:** GPU: NVIDIA

**References:** <https://www.nvidia.com/en-us/geforce/news/gfecnt/reflex-low-latency-platform/>

### NVIDIA maximum performance

`nvidia.power.prefer-max` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Keeps the NVIDIA GPU at high clocks while a 3D application runs instead of lowering them under light load.

**What it changes:** Sets the global driver profile setting PREFERRED_PSTATE (0x1057EB71) = 1 (Prefer maximum performance), the same value NVIDIA Control Panel writes. Restoring returns the setting to what it was, or to the driver default if it was never changed.

**Benefit:** Avoids clock drops that can cause frame-time spikes in light or menu-heavy scenes.

**Drawbacks:** Higher power draw and temperature while 3D apps are open (including some launchers and browsers using the GPU).

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**Requires:** GPU: NVIDIA

**References:** <https://github.com/NVIDIA/nvapi/blob/main/NvApiDriverSettings.h>

### NVIDIA threaded optimization

`nvidia.threaded-optimization.on` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Lets the NVIDIA OpenGL driver use more CPU threads.

**What it changes:** Sets the global driver profile setting OGL_THREAD_CONTROL (0x20C1221E) = 1 (On). Affects OpenGL games only; DirectX and Vulkan games (including Counter-Strike 2) are not affected.

**Benefit:** Higher FPS in some CPU-limited OpenGL games (Minecraft Java and others).

**Drawbacks:** Some OpenGL titles stutter with it on; the default (Auto) decides per game.

**Optional:** no preset applies it.

**Requires:** GPU: NVIDIA

### NVIDIA unlimited shader cache

`nvidia.shader-cache.unlimited` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

The driver keeps all compiled shaders instead of evicting old ones when the default size is reached.

**What it changes:** Sets the global driver profile setting PS_SHADERDISKCACHE_MAX_SIZE (0x00AC8497) = 0xFFFFFFFF (Unlimited). The cache lives in %LocalAppData%\NVIDIA\DXCache and GLCache.

**Benefit:** Fewer shader recompilations (stutter) when you switch between many games.

**Drawbacks:** The cache can grow to several GB. Cleanup can remove it.

**Requires:** GPU: NVIDIA

### NVIDIA V-Sync off

`nvidia.vsync.force-off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

The driver ignores V-Sync requests from games.

**What it changes:** Sets the global driver profile setting VSYNCMODE (0x00A879CF) = 0x08416747 (Force off). Games can no longer turn V-Sync on.

**Benefit:** No V-Sync input latency, even in games that force it.

**Drawbacks:** Screen tearing. With G-SYNC, NVIDIA recommends V-Sync On in the control panel plus a frame cap instead.

**Optional:** no preset applies it.

**Requires:** GPU: NVIDIA

## Mouse & Keyboard

### Advanced key repeat

`input.keyboard.turbo-repeat` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

The normal keyboard settings stop at about 30 repeats per second. This uses Filter Keys, a Windows accessibility feature, to go past that limit.

**What it changes:** Under HKCU\Control Panel\Accessibility\Keyboard Response sets Flags = "59" (Filter Keys on, its Right Shift shortcut off), DelayBeforeAcceptance = "0", AutoRepeatDelay = "200", AutoRepeatRate = "15" and BounceTime = "0", and applies them with SPI_SETFILTERKEYS. While it is on, these times replace the normal key repeat settings. Only auto-repeat changes; the time between pressing a key and the game seeing it does not.

**Benefit:** Faster text deletion and navigation, and faster repeats in programs that use a held key.

**Drawbacks:** Easier to type repeated characters by accident. It replaces "Disable Filter Keys prompt", which it already includes: restore that one first.

**Optional:** no preset applies it.

**Conflicts with:** `input.filterkeys.shortcut-off`

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-filterkeys>

### Block contrast shortcut

`input.highcontrast.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Disables the keyboard shortcut that switches the screen to High Contrast colors.

**What it changes:** Sets HKCU\Control Panel\Accessibility\HighContrast\Flags = "122" (default "126"): clears HCF_HOTKEYACTIVE (0x4). High Contrast stays available in Settings. Applies at the next sign-in.

**Benefit:** No accidental color switch while gaming.

**Drawbacks:** People who rely on the shortcut must use Settings.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-highcontrasta>

### Block language switching

`input.language-hotkey.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Removes the key combinations that change the input language and the keyboard layout.

**What it changes:** Sets Hotkey, Language Hotkey and Layout Hotkey to "3" in HKCU\Keyboard Layout\Toggle.

**Benefit:** Running and crouching in a game does not change your layout.

**Drawbacks:** Change the layout with Win + Space or from the taskbar.

**Optional:** no preset applies it.

### Block Narrator shortcut

`input.narrator.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Disables the keyboard shortcut that starts Narrator, the built-in screen reader.

**What it changes:** Sets HKCU\Software\Microsoft\Narrator\NoRoam\WinEnterLaunchEnabled = 0. Narrator stays available in Settings.

**Benefit:** No screen reader starting by accident.

**Drawbacks:** People who rely on the shortcut must start Narrator from Settings.

**Optional:** no preset applies it.

### Disable Filter Keys prompt

`input.filterkeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Holding Right Shift for 8 seconds no longer turns on Filter Keys. Filter Keys itself stays available in Settings.

**What it changes:** Sets HKCU\Control Panel\Accessibility\Keyboard Response\Flags = "122" (default 126; clears FKF_HOTKEYACTIVE) and applies it with SPI_SETFILTERKEYS. Exact effect: when Filter Keys is on, Windows ignores brief or repeated keystrokes and slows repeat; that can make keys feel unresponsive in games. This only removes the accidental shortcut. It does not change Filter Keys if you use it on purpose.

**Benefit:** Filter Keys cannot turn on by accident while you hold Shift in a game.

**Drawbacks:** People who rely on the shortcut must enable Filter Keys in Settings > Ease of Access instead.

**Conflicts with:** `input.keyboard.turbo-repeat`

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-filterkeys>

### Disable mouse acceleration

`input.mouse.precision-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

The pointer moves the same distance for the same hand movement, whatever the speed.

**What it changes:** Sets HKCU\Control Panel\Mouse MouseSpeed = "0", MouseThreshold1 = "0", MouseThreshold2 = "0" and applies them immediately with SystemParametersInfo(SPI_SETMOUSE). Exact effect: Windows stops multiplying pointer movement when you move the mouse fast. Games that read raw input (Counter-Strike 2, most modern shooters) are not affected either way; this matters on the desktop and in games that use the Windows cursor.

**Benefit:** Consistent, predictable aim in games that use the Windows pointer; easier muscle memory.

**Drawbacks:** On large or high-resolution screens you may need a higher pointer speed or mouse DPI to cross the screen.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Disable Mouse Keys shortcut

`input.mousekeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Mouse Keys lets the number pad move the pointer. Its shortcut is easy to hit by accident in games.

**What it changes:** Sets HKCU\Control Panel\Accessibility\MouseKeys\Flags = "58" (default "62"): clears MKF_HOTKEYACTIVE (0x4). Mouse Keys stays available in Settings. Applies at the next sign-in.

**Benefit:** No surprise accessibility dialog in the middle of a game.

**Drawbacks:** People who rely on the shortcut must turn Mouse Keys on from Settings.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-mousekeys>

### Disable Sticky Keys prompt

`input.stickykeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Pressing Shift five times no longer opens the Sticky Keys prompt and minimizes your game. Sticky Keys stays available in Settings.

**What it changes:** Sets HKCU\Control Panel\Accessibility\StickyKeys\Flags = "506" (default 510; clears SKF_HOTKEYACTIVE) and applies it with SPI_SETSTICKYKEYS.

**Benefit:** No accidental prompts that alt-tab you out of a game.

**Drawbacks:** People who rely on the shortcut must enable Sticky Keys in Settings instead.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-stickykeys>

### Disable Toggle Keys shortcut

`input.togglekeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Holding Num Lock for 5 seconds no longer turns on Toggle Keys (beeps on Caps/Num/Scroll Lock).

**What it changes:** Sets HKCU\Control Panel\Accessibility\ToggleKeys\Flags = "58" (default 62; clears TKF_HOTKEYACTIVE) and applies it with SPI_SETTOGGLEKEYS.

**Benefit:** No accidental prompt during games.

**Drawbacks:** People who rely on the shortcut must enable Toggle Keys in Settings instead.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-togglekeys>

### Fast hover previews

`input.mouse.hover-fast` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Shortens the time the pointer must rest on something before Windows treats it as a hover (tooltips, taskbar previews).

**What it changes:** Sets HKCU\Control Panel\Mouse\MouseHoverTime = "100" ms (default "400"). Applies at the next sign-in.

**Benefit:** The desktop feels more responsive.

**Drawbacks:** Tooltips can pop up while you are just moving the mouse past things.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Fast key repeat

`input.keyboard.fast-repeat` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

A held key starts repeating sooner and repeats faster.

**What it changes:** Sets HKCU\Control Panel\Keyboard KeyboardDelay = "0" (about 250 ms, the shortest of four steps) and KeyboardSpeed = "31" (about 30 characters per second, the fastest), applied immediately with SPI_SETKEYBOARDDELAY and SPI_SETKEYBOARDSPEED. Exact effect: only auto-repeat timing changes; the time between pressing a key and the game seeing it does not change. Games read key down/up events, so this does not reduce input lag.

**Benefit:** Faster text navigation and deletion; snappier held-key repeats in menus.

**Drawbacks:** Easier to type repeated characters by accident.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Neutral pointer speed

`input.mouse.speed-1to1` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Sets the Windows pointer speed slider to the middle notch, where one mouse count moves the pointer one pixel.

**What it changes:** Sets HKCU\Control Panel\Mouse\MouseSensitivity = "10" and applies it with SPI_SETMOUSESPEED. Exact effect: other notches multiply movement by a factor (for example 0.75 or 1.5) and skip or repeat pixels; 6/11 does neither. Adjust sensitivity with mouse DPI instead.

**Benefit:** No pixel skipping from Windows scaling.

**Drawbacks:** If you used a different speed, the pointer will feel faster or slower until you adjust DPI.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

## Network

### Disable network throttling

`net.throttling.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Windows limits how many network packets non-media programs may process per millisecond while audio or video plays, so playback never stutters. This turns that limit off.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\NetworkThrottlingIndex = 0xFFFFFFFF (default 10, i.e. 10 packets per ms). Read by the Multimedia Class Scheduler service at startup. The limit was designed for 100 Mbit networks; at gigabit speeds it can cap throughput while music or a stream plays in the background.

**Benefit:** Downloads and game traffic are not capped while music, Discord audio or a video plays.

**Drawbacks:** Very heavy network traffic can make audio playback less smooth on slow processors. It does not lower your ping to game servers.

**References:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Disable update sharing

`net.delivery-optimization.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

By default Windows can upload parts of updates and Store apps to other PCs, which uses your upload bandwidth in the background. After this, updates are downloaded only from Microsoft.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization\DODownloadMode = 0 (HTTP only, no peer-to-peer). Updates keep working normally.

**Benefit:** No background uploads that can raise ping during games on slow connections.

**Drawbacks:** PCs on the same home network no longer share downloaded updates with each other.

**References:** <https://learn.microsoft.com/windows/deployment/do/waas-delivery-optimization-reference#download-mode>

## Privacy

### Disable activity history

`privacy.activity-history.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Windows stops recording and uploading the apps and files you open.

**What it changes:** Sets the policies HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0 and UploadUserActivities = 0.

**Benefit:** No activity timeline is stored or synced.

**Drawbacks:** Timeline / "continue where you left off" features stop working.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-privacy>

### Disable advertising ID

`privacy.advertising-id.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Apps can no longer use your advertising ID to show personalized ads.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0.

**Benefit:** Less cross-app ad tracking.

**Drawbacks:** Ads in apps become less relevant.

### Disable app launch tracking

`privacy.app-launch-tracking.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows from recording which programs you open to order the Start menu and search.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Start_TrackProgs = 0.

**Benefit:** Less usage history on the PC.

**Drawbacks:** The "most used" list disappears and the Run dialog may stop keeping its history.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable crash reports

`privacy.error-reporting.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Crash reports are no longer collected or sent to Microsoft.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\Disabled = 1.

**Benefit:** No crash report uploads; less disk activity right after a crash.

**Drawbacks:** Microsoft cannot offer fixes for your crashes; local crash reports for troubleshooting are not created.

**Optional:** no preset applies it.

### Disable cross-device sharing

`privacy.cross-device.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

Turns off "continue on another device" features.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\System\EnableCdp = 0.

**Benefit:** Less background communication with other devices.

**Drawbacks:** Phone Link, nearby sharing and similar features stop working.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable feedback requests

`privacy.feedback-requests.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Sets the Windows feedback frequency to Never.

**What it changes:** Sets HKCU\Software\Microsoft\Siuf\Rules\NumberOfSIUFInPeriod = 0.

**Benefit:** Fewer interruptions.

**Drawbacks:** None known.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable location

`privacy.location.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off the Windows location service for every user and app on this PC.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors\DisableLocation = 1.

**Benefit:** Your position is not shared with apps, websites or Microsoft.

**Drawbacks:** Weather, maps, "Find my device" and the automatic time zone stop working. Some Wi-Fi tools cannot list networks.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-admx-sensors>

### Disable online speech

`privacy.online-speech.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off cloud speech recognition. Recognition that runs on the PC keeps working.

**What it changes:** Sets HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy\HasAccepted = 0.

**Benefit:** Voice data is not sent to the online speech service.

**Drawbacks:** Voice typing (Win + H) and apps that use cloud speech stop working.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable personalized offers

`privacy.tailored-experiences.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Microsoft stops using diagnostic data to personalize tips, ads and recommendations.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0.

**Benefit:** Less personalization based on usage data.

**Drawbacks:** None for normal use.

### Disable program inventory

`privacy.app-inventory.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off the compatibility inventory of apps, files, devices and drivers.

**What it changes:** Sets the policies DisableInventory = 1 and AITEnable = 0 in HKLM\SOFTWARE\Policies\Microsoft\Windows\AppCompat.

**Benefit:** Less data about installed software leaves the PC.

**Drawbacks:** Windows may not warn about incompatible programs before a major update.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-admx-appcompat>

### Disable settings sync

`privacy.settings-sync.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off syncing of Windows settings between PCs that use the same Microsoft account.

**What it changes:** Sets the policies DisableSettingSync = 2 and DisableSettingSyncUserOverride = 1 in HKLM\SOFTWARE\Policies\Microsoft\Windows\SettingSync.

**Benefit:** Settings are not uploaded.

**Drawbacks:** A new PC will not receive your settings. The switch in Settings becomes locked.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable telemetry service

`privacy.diagtrack.disabled` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

Stops the Connected User Experiences and Telemetry service from starting.

**What it changes:** Sets the DiagTrack service start type to Disabled. Takes full effect after restart.

**Benefit:** The service that uploads diagnostic data no longer runs.

**Drawbacks:** Windows feedback and some diagnostic features stop working. Windows updates can re-enable the service; OUROBOROS will show it as reverted.

### Disable typing collection

`privacy.typing-personalization.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off the personal dictionary Windows builds from what you type and write.

**What it changes:** Sets RestrictImplicitTextCollection = 1 and RestrictImplicitInkCollection = 1 in HKCU\Software\Microsoft\InputPersonalization, HarvestContacts = 0 in its TrainedDataStore key and AcceptedPrivacyPolicy = 0 in HKCU\Software\Microsoft\Personalization\Settings.

**Benefit:** Less personal text is stored.

**Drawbacks:** Typing suggestions and handwriting recognition become less accurate.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Disable typing statistics

`privacy.typing-insights.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off the typing statistics page in Windows Settings.

**What it changes:** Sets HKCU\Software\Microsoft\Input\Settings\InsightsEnabled = 0.

**Benefit:** Typing statistics are no longer recorded.

**Drawbacks:** The typing insights page stays empty.

### Hide language list

`privacy.language-list.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows from giving your language list to websites.

**What it changes:** Sets HKCU\Control Panel\International\User Profile\HttpAcceptLanguageOptOut = 1.

**Benefit:** One less detail that sites can use to identify you.

**Drawbacks:** Some sites may open in the wrong language.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services>

### Minimum diagnostic data

`privacy.telemetry.minimum` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Limits the diagnostic data Windows sends to Microsoft. This is a privacy setting, not a performance setting.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 0. Enterprise, Education and LTSC editions honor 0 (Security level); Home and Pro treat 0 as 1 (Required).

**Benefit:** Less diagnostic data leaves the PC.

**Drawbacks:** Some Windows Insider and troubleshooting features require higher levels.

**References:** <https://learn.microsoft.com/windows/privacy/configure-windows-diagnostic-data-in-your-organization>

## Storage & Memory

### Disable last access record

`storage.last-access.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: yes

NTFS can write a "last opened" date every time a file is read. This stops those extra writes.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\NtfsDisableLastAccessUpdate = 0x80000001, the same value as "fsutil behavior set disablelastaccess 1". The high bit marks it as user-managed so Windows does not change it back. Takes effect after a restart.

**Benefit:** Fewer small writes when games and Windows read many files.

**Drawbacks:** Backup or cleanup tools that sort by "last opened" lose that information.

**References:** <https://learn.microsoft.com/windows-server/administration/windows-commands/fsutil-behavior>

### Disable prefetch

`memory.prefetch.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Windows watches which files programs open at startup and preloads them next time. On a fast SSD there is little to gain from it.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters\EnablePrefetcher = 0 (default 3). Takes effect after a restart. Often paired with turning off SysMain.

**Benefit:** Less background disk activity right after boot.

**Drawbacks:** Apps and boot can start slower, especially on hard disks.

**Optional:** no preset applies it.

### Disable short file names

`storage.short-names.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

For compatibility with very old programs, NTFS gives every new file a second, short name. This stops creating them for new files.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\NtfsDisable8dot3NameCreation = 1 (default 2, per volume). Existing short names are kept. Takes effect after a restart.

**Benefit:** Slightly faster creation of files in folders with many files.

**Drawbacks:** Some very old 16-bit era installers may fail on new folders.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows-server/administration/windows-commands/fsutil-8dot3name>

### Keep hard disk active

`storage.disk-sleep.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Stops the active power plan from turning off idle hard disks.

**What it changes:** Sets "Turn off hard disk after" to 0 (never) on AC power in the active power plan.

**Benefit:** No freeze of a few seconds when a game or file is on a hard disk that was asleep.

**Drawbacks:** Hard disks keep spinning and use a little more power. No effect on SSDs.

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**References:** <https://learn.microsoft.com/windows-hardware/customize/power-settings/disk-settings-disk-idle-timeout>

### Keep the kernel in memory

`memory.paging-executive.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

When memory is short, Windows can move parts of its own kernel and drivers to disk. This keeps them in RAM.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\DisablePagingExecutive = 1 (default 0). Takes effect after a restart. Only matters when RAM runs out.

**Benefit:** Avoids hitches from kernel code being read back from disk on PCs that run out of memory.

**Drawbacks:** A little less RAM available to programs. No change on PCs with enough RAM.

## USB & HID

### Disable USB suspend

`usb.selective-suspend.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Windows stops putting idle USB devices into a low-power state on the current power plan.

**What it changes:** Sets the active power plan setting USB selective suspend (subgroup 2a737441-1930-4402-8d77-b2bebba308a3, setting 48e6b7a6-50f5-4782-a5d4-53bb8f07e226) to Disabled for both plugged-in and battery. Mice and keyboards in use rarely suspend; the setting mainly affects idle devices such as audio interfaces, controllers and hubs.

**Benefit:** Avoids wake-up delays or dropouts of USB devices that suspend while idle.

**Drawbacks:** Slightly higher power use, mostly relevant on laptops. Applies to the active power plan only.

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/usbcon/usb-selective-suspend>

### USB 3 at full power

`usb.link-power.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Windows stops lowering the power of USB 3 connections between transfers. This is separate from putting an idle device to sleep.

**What it changes:** Sets the hidden power plan setting USB 3 Link Power Management (subgroup 2a737441-1930-4402-8d77-b2bebba308a3, setting d4e98f31-5ffe-4ce1-be31-1b38b384c009) to Off for both plugged-in and battery. Mice and keyboards normally use USB 2 and are not affected.

**Benefit:** May stop disconnections of USB 3 devices that handle link power saving badly.

**Drawbacks:** Slightly higher power use, mostly relevant on laptops. Applies to the active power plan only.

**Optional:** no preset applies it.

**Battery:** uses more power; not recommended on laptops.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/usbcon/usb-3-0-lpm-mechanism->

## Visual Effects

### Disable desktop peek

`visual.aero-peek.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Peek turns every window transparent when the pointer rests on the far right of the taskbar. This turns that off.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\DWM\EnableAeroPeek = 0 (default 1). Applies at the next sign-in.

**Benefit:** No accidental desktop peek when the mouse hits the corner.

**Drawbacks:** The quick look at the desktop is gone; Win+D still works.

**Optional:** no preset applies it.

### Disable icon shadows

`visual.icon-shadows.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Removes the drop shadow behind the text of desktop icons.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ListviewShadow = 0 (default 1). Applies after Explorer restarts or at the next sign-in.

**Benefit:** Crisper icon labels on plain wallpapers.

**Drawbacks:** Labels can be harder to read on busy wallpapers.

**Optional:** no preset applies it.

### Disable taskbar animation

`visual.taskbar-animation.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Stops the animations of taskbar buttons and thumbnails.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAnimations = 0 (default 1). Read by Explorer; applies after Explorer restarts or at the next sign-in.

**Benefit:** A snappier taskbar.

**Drawbacks:** Purely cosmetic change.

**Optional:** no preset applies it.

### Disable transparency

`visual.transparency.off` | Evidence: **No measurable benefit** | Risk: **Low** | Admin: no | Restart: no

Windows blurs what is behind the taskbar, Start menu and some windows. This makes those surfaces solid colors instead.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0 (default 1). Same as Settings > Personalization > Colors > Transparency effects. Applies immediately. The blur is drawn by the Desktop Window Manager on the GPU.

**Benefit:** Slightly less GPU work for the desktop. Can help weak integrated graphics.

**Drawbacks:** The desktop looks flatter. A fullscreen game is not composited by the desktop, so it gains nothing there.

### Disable window animation

`visual.window-animation.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: yes

Removes the short zoom animation when a window is minimized, maximized or restored.

**What it changes:** Sets HKCU\Control Panel\Desktop\WindowMetrics\MinAnimate = "0" (default "1"). Equivalent to unticking "Animate windows when minimizing and maximizing" in System Properties > Performance. Takes effect at the next sign-in.

**Benefit:** Alt-Tab out of a game and back feels faster.

**Drawbacks:** Less visual feedback when a window changes state.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>

### Full quality wallpaper

`visual.wallpaper.full-quality` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Windows recompresses JPEG wallpapers to about 85% quality, which adds visible artifacts. This keeps the original quality.

**What it changes:** Sets HKCU\Control Panel\Desktop\JPEGImportQuality = 100 (not present by default, which means 85). Applies the next time a wallpaper is set.

**Benefit:** Sharper wallpaper with no banding.

**Drawbacks:** None of note.

## Windows

### Allow long paths

`win.long-paths.on` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Removes the old limit of 260 characters in folder and file paths for programs that support it.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\FileSystem\LongPathsEnabled = 1. Each program reads it when it starts.

**Benefit:** Fewer "path too long" errors with mods, backups and development tools.

**Drawbacks:** Older programs, and File Explorer in some cases, still have the limit and may not open those files.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation>

### Block driver replacement

`win.driver-search.off` | Evidence: **No performance claim** | Risk: **Medium** | Admin: yes | Restart: no

Stops the automatic driver search in Windows Update, so the video driver you chose is not replaced.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching\SearchOrderConfig = 0.

**Benefit:** Your driver version stays the same.

**Drawbacks:** New devices may need a manual driver, and driver security fixes do not arrive by themselves.

**Optional:** no preset applies it.

### Block promoted apps

`win.consumer-features.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Stops Windows from installing promoted third-party apps and showing app suggestions for new user profiles.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableWindowsConsumerFeatures = 1. Microsoft documents that this policy only takes effect on Enterprise and Education editions (including LTSC/IoT Enterprise).

**Benefit:** Fewer unwanted app installs and Start menu promotions.

**Drawbacks:** None for normal use.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-experience#allowwindowsconsumerfeatures>

### Clean lock screen

`win.lockscreen-tips.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off fun facts, tips and promotions on the lock screen.

**What it changes:** Sets RotatingLockScreenOverlayEnabled, SubscribedContent-338387Enabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Benefit:** A clean lock screen.

**Drawbacks:** None known.

### Disable AI in Edge

`win.edge-ai.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Stops Microsoft Edge from downloading its local AI model, hides the sidebar and turns off AI search in the browsing history.

**What it changes:** Sets under HKLM\SOFTWARE\Policies\Microsoft\Edge: GenAILocalFoundationalModelSettings = 1 (do not download; an existing model is deleted), HubsSidebarEnabled = 0 and EdgeHistoryAISearchEnabled = 0.

**Benefit:** Frees the disk space of the local AI model and leaves Edge simpler.

**Drawbacks:** Edge shows "Managed by your organization". Microsoft says the sidebar and history parts do not apply to a profile signed in with a Microsoft account.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/deployedge/microsoft-edge-policies/GenAILocalFoundationalModelSettings> <https://learn.microsoft.com/deployedge/microsoft-edge-policies/HubsSidebarEnabled> <https://learn.microsoft.com/deployedge/microsoft-edge-policies/EdgeHistoryAISearchEnabled>

### Disable AI in Notepad

`win.notepad-ai.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off the AI features (rewrite, summarize, write) in the Windows 11 Notepad app.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\WindowsNotepad\DisableAIFeatures = 1. Works with Notepad 11.2503.16.0 or later.

**Benefit:** A simpler Notepad, and no text is sent to the online AI service.

**Drawbacks:** The AI writing tools are unavailable in Notepad.

**Optional:** no preset applies it.

**Requires:** Windows build 22621+

**References:** <https://learn.microsoft.com/windows/client-management/manage-notepad>

### Disable AI in Paint

`win.paint-ai.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off Cocreator, Generative fill and Image Creator in the Windows 11 Paint app.

**What it changes:** Sets DisableCocreator, DisableGenerativeFill and DisableImageCreator = 1 under HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint. Takes effect when Paint opens again.

**Benefit:** A simpler Paint, and no picture or text is sent to the online AI service.

**Drawbacks:** The AI image tools are unavailable in Paint.

**Optional:** no preset applies it.

**Requires:** Windows build 22621+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai>

### Disable all notifications

`win.toasts.off` | Evidence: **No performance claim** | Risk: **Medium** | Admin: no | Restart: no

Turns off notifications from apps and from Windows for your user.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications\ToastEnabled = 0.

**Benefit:** Nothing covers a game.

**Drawbacks:** You also miss useful notices, such as messages, calendar and security warnings.

**Optional:** no preset applies it.

### Disable automatic maintenance

`win.auto-maintenance.off` | Evidence: **No performance claim** | Risk: **Medium** | Admin: yes | Restart: no

Turns off the daily maintenance that runs when the PC is idle.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance\MaintenanceDisabled = 1.

**Benefit:** No disk activity from maintenance when you leave the PC for a moment.

**Drawbacks:** Automatic drive optimization (TRIM and defragmentation) also stops: run "Optimize Drives" yourself once a month.

**Optional:** no preset applies it.

### Disable AutoPlay

`win.autoplay.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off AutoPlay for USB drives, cards and discs.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers\DisableAutoplay = 1.

**Benefit:** Safer with unknown drives, and no pop-up over a game.

**Drawbacks:** You open the drive yourself in File Explorer.

**Optional:** no preset applies it.

### Disable background apps

`win.background-apps.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Prevents Microsoft Store (UWP) apps from running in the background. Desktop programs are not affected.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\GlobalUserDisabled = 1 (the Windows 10 switch) and the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy\LetAppsRunInBackground = 2 (Force deny), which Windows 11 needs because it no longer has the general switch.

**Benefit:** Fewer background processes from Store apps.

**Drawbacks:** Store apps (Mail, Calendar, WhatsApp, Phone Link) stop showing notifications until opened, and the per-app choice in Settings is locked.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-privacy#letappsruninbackground>

### Disable Click to Do

`win.click-to-do.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Click to Do takes a picture of the screen and analyzes it on the PC to suggest actions. This turns it off.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI\DisableClickToDo = 1. The feature exists only on Copilot+ PCs. Microsoft does not list the Home edition as supported.

**Benefit:** No accidental screen analysis with Win + click or Win + Q.

**Drawbacks:** The Click to Do shortcuts stop working.

**Optional:** no preset applies it.

**Requires:** Windows build 26100+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#disableclicktodo>

### Disable Fast Startup

`win.fast-startup.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

Makes Shut down perform a full shutdown instead of a partial hibernation of the kernel.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0. With Fast Startup on, drivers and the kernel session survive shutdown, so stale driver state can persist until a real restart.

**Benefit:** Every boot starts with fresh driver state; driver and BIOS setting changes apply after shutdown, not only after restart.

**Drawbacks:** Cold boot takes a few seconds longer.

**Optional:** no preset applies it.

### Disable File Explorer ads

`win.explorer-ads.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off promotional banners in File Explorer.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\ShowSyncProviderNotifications = 0.

**Benefit:** Fewer promotions.

**Drawbacks:** Some OneDrive notices inside File Explorer are hidden too.

### Disable news and weather

`win.news-interests.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Removes the weather and news widget from the Windows 10 taskbar.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Feeds\EnableFeeds = 0. Windows 10 only.

**Benefit:** Removes a background web view that periodically refreshes content.

**Drawbacks:** No taskbar weather/news.

**Optional:** no preset applies it.

**Requires:** Windows build up to 19045

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-feeds>

### Disable Remote Assistance

`win.remote-assistance.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Turns off the old Windows Remote Assistance feature.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Remote Assistance\fAllowToGetHelp = 0.

**Benefit:** One less way into the PC.

**Drawbacks:** Remote Assistance invitations do not work. AnyDesk, TeamViewer and Remote Desktop are not affected.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-remoteassistance>

### Disable Settings suggestions

`win.settings-suggestions.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off suggested content in the Settings app.

**What it changes:** Sets SubscribedContent-338393Enabled, SubscribedContent-353694Enabled, SubscribedContent-353696Enabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Benefit:** Fewer promotions.

**Drawbacks:** None known.

### Disable Start suggestions

`win.start-suggestions.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Hides suggested apps in Start, tips on the lock screen and silent installation of suggested apps for the current user.

**What it changes:** Writes three per-user values under HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager: SystemPaneSuggestionsEnabled = 0, SubscribedContent-338388Enabled = 0, SilentInstalledAppsEnabled = 0.

**Benefit:** Cleaner Start menu, no surprise app installs.

**Drawbacks:** You stop seeing Windows tips.

### Disable the old Copilot

`win.copilot.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off the first Copilot, the sidebar that was part of Windows. The newer Copilot is a separate app: remove it on the Apps page.

**What it changes:** Sets the per-user policy HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1. Microsoft marks this policy as deprecated and states that it does not control the new Copilot app.

**Benefit:** Removes an AI feature you may not want.

**Drawbacks:** Copilot is unavailable until you restore this setting.

**Requires:** Windows build 19045+; Windows build up to 22631

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#turnoffwindowscopilot>

### Disable web results

`win.web-search.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Start menu search shows only local results instead of sending what you type to Bing.

**What it changes:** Sets HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1, HKCU\Software\Microsoft\Windows\CurrentVersion\Search\BingSearchEnabled = 0 and the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search\ConnectedSearchUseWeb = 0. Microsoft documents the last one for Enterprise, Education and IoT Enterprise. Takes effect after Explorer restarts or you sign out.

**Benefit:** Faster, local-only search results; typed text is not sent online.

**Drawbacks:** No web suggestions in Start. Windows 11 26H2 can ignore this: there, also turn off web searches in Settings > Privacy & security > Search.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-search#donotusewebresults>

### Disable welcome screens

`win.welcome-screens.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off the full-screen pages that Windows shows after updates.

**What it changes:** Sets SubscribedContent-310093Enabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager and ScoobeSystemSettingEnabled = 0 in the UserProfileEngagement key.

**Benefit:** You reach the desktop directly.

**Drawbacks:** You will not see the summary of new features.

### Disable Widgets

`win.widgets.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Disables the Windows 11 Widgets board and its taskbar button.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Dsh\AllowNewsAndInterests = 0. Windows 11 only.

**Benefit:** The Widgets web host no longer runs in the background.

**Drawbacks:** No Widgets board.

**Optional:** no preset applies it.

**Requires:** Windows build 22000+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-newsandinterests>

### Disable Windows Recall

`win.recall.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows Recall from saving screen snapshots on Copilot+ PCs.

**What it changes:** Sets the per-user policy HKCU\Software\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1. Recall exists only on Windows 11 24H2 (build 26100) and newer on Copilot+ hardware.

**Benefit:** No screen snapshots are stored on disk.

**Drawbacks:** Recall search stops working.

**Requires:** Windows build 26100+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#disableaidataanalysis>

### Disable Windows tips

`win.tips.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Turns off notifications with tips and suggestions about Windows.

**What it changes:** Sets SubscribedContent-338389Enabled, SoftLandingEnabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager.

**Benefit:** Fewer interruptions, also in games.

**Drawbacks:** None known.

### Do not reopen apps

`win.restart-apps.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows from saving and reopening apps when you sign in.

**What it changes:** Sets HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon\RestartApps = 0.

**Benefit:** Fewer programs in the background right after start.

**Drawbacks:** You open your apps yourself.

**Optional:** no preset applies it.

### End task on the taskbar

`win.end-task.on` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Shows "End task" in the right-click menu of the taskbar.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings\TaskbarEndTask = 1.

**Benefit:** A frozen app closes without opening Task Manager.

**Drawbacks:** Unsaved work in the app you close is lost.

**Requires:** Windows build 22631+

### Hide recommendations in Start

`win.start-recommended.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Removes the section of the Windows 11 Start menu that shows recent files, new apps and suggestions.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer\HideRecommendedSection = 1. Takes effect after you sign out. Microsoft does not list the Home edition as supported.

**Benefit:** More room for your pinned apps, and people near the screen do not see your recent files.

**Drawbacks:** You lose the shortcut to recent files in Start.

**Optional:** no preset applies it.

**Requires:** Windows build 22621+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-start#hiderecommendedsection>

### Immediate startup programs

`win.startup-delay.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

After sign-in Windows holds back startup programs for a few seconds. This removes that wait.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize\StartupDelayInMSec = 0. The key does not exist by default.

**Benefit:** Apps in Startup open sooner after sign-in.

**Drawbacks:** On slow disks, everything starting at once can make the first seconds after sign-in feel busier.

### Instant menus

`win.menu-delay.zero` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Cascading menus open immediately instead of after the default 400 ms hover delay.

**What it changes:** Sets HKCU\Control Panel\Desktop\MenuShowDelay = "0" (string). Applies after sign-out.

**Benefit:** The desktop feels more responsive.

**Drawbacks:** Menus may open when you only pass over them.

**Optional:** no preset applies it.

**References:** <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfoa>
