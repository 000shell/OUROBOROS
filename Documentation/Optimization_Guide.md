# Optimization Guide

Generated from the tweak database by `tools/gen-optimization-guide.ps1`. Do not edit by hand.

Every optimization is a list of registry values or service start types. Before applying, OUROBOROS stores the original value of each one (including "did not exist"), so Restore puts the exact previous state back.

**Evidence classes:** *Performance verified* = repeatable lab measurements on the stated hardware. *Conditional* = helps in specific situations. *Experimental* = not proven; lab testing decides. *No measurable benefit* = tested, nothing found. *Not recommended* = caused problems. *No performance claim* = privacy, security or quality-of-life setting.

## CPU & Power

### Disable SysMain (Superfetch)

`cpu.sysmain.disabled` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: yes

Stops the service that preloads frequently used apps into RAM.

**What it changes:** Sets the SysMain service start type to Disabled. On SSD systems the prefetch benefit is small; on HDD systems it speeds up app launches, so keep it there.

**Benefit:** Less background disk and memory activity, mostly right after boot.

**Drawbacks:** Apps can open slower, especially on hard drives. Memory compression management also stops.

### Disable Windows Search indexing

`cpu.search-indexer.disabled` | Evidence: **Conditional** | Risk: **Medium** | Admin: yes | Restart: yes

Stops the background indexer that catalogs files for fast search.

**What it changes:** Sets the WSearch service start type to Disabled. Indexing runs mostly when the PC is idle.

**Benefit:** No indexing bursts of disk and CPU activity.

**Drawbacks:** Start menu, Explorer and Outlook search become slow and less complete.

### Foreground priority boost: short, fixed quanta

`cpu.priority-separation.short-fixed` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

Changes how the Windows scheduler splits CPU time between the foreground app and background work.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl\Win32PrioritySeparation = 0x26 (38): short quanta, fixed length, 3x boost for the foreground process. Client Windows default is 2. Effect on frame times is disputed; OUROBOROS lab results decide its classification.

**Benefit:** May slightly favor the game over background work on CPUs with few cores.

**Drawbacks:** Background tasks get less CPU time while a game is in focus.

### Multimedia scheduler: reserve less CPU for background

`cpu.mmcss.responsiveness` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

Lowers the share of CPU the multimedia scheduler (MMCSS) keeps for low-priority tasks.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\SystemResponsiveness = 10 (default 20). Values below 10 are treated as 20 by Windows, so 0 is not used. Only affects threads registered with MMCSS (audio, some games).

**Benefit:** Registered multimedia threads may get more CPU time.

**Drawbacks:** No proven gaming benefit; can starve background tasks under full load.

**References:** <https://learn.microsoft.com/windows/win32/procthread/multimedia-class-scheduler-service>

### Turn off PCI Express link power management

`cpu.pcie-aspm.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

PCI Express links (graphics card, NVMe drive, network card) stay in full-power state instead of entering low-power states when idle.

**What it changes:** Sets the active power plan setting Link State Power Management (subgroup 501a4d13-42af-4429-9fd1-a8218c268e20, setting ee12f906-d277-404b-b6da-e5fa1a576df5) to Off for plugged-in and battery. Waking a link takes microseconds; the gaming effect is usually not measurable.

**Benefit:** Removes link wake-up latency; can fix rare device dropouts on some boards.

**Drawbacks:** Higher idle power use.

### Turn off power throttling

`cpu.power-throttling.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Stops Windows from running background processes on efficient, low-clock states.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerThrottling\PowerThrottlingOff = 1. Power throttling mostly acts on laptops running on battery or the Balanced plan; on a desktop with a high-performance plan it rarely engages.

**Benefit:** Background tools (voice chat, overlays) keep full clocks.

**Drawbacks:** Higher power use and heat on laptops.

**Requires:** Windows build 16299+

## Gaming

### Turn off fullscreen optimizations globally

`gaming.fso.global-off` | Evidence: **Experimental** | Risk: **Low** | Admin: no | Restart: no

Forces exclusive fullscreen behavior for DirectX games instead of Windows' optimized borderless presentation.

**What it changes:** Sets HKCU\System\GameConfigStore\GameDVR_FSEBehaviorMode = 2 and GameDVR_HonorUserFSEBehaviorMode = 1. Modern flip-model presentation usually matches exclusive fullscreen latency, so the effect depends on the game.

**Benefit:** Can fix stutter or alt-tab problems in some older DirectX 9/11 games.

**Drawbacks:** Slower alt-tab; overlays and HDR may behave differently.

### Turn off Game DVR background recording

`gaming.game-dvr.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Turns off the Xbox Game Bar background recording that can capture the last minutes of gameplay.

**What it changes:** Sets HKCU\System\GameConfigStore\GameDVR_Enabled = 0 and the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR = 0. When background recording is active it costs GPU encoder time and some frames; when it is already off this changes nothing.

**Benefit:** No hidden video encoding while gaming.

**Drawbacks:** Game Bar can no longer record clips.

### Turn on Windows Game Mode

`gaming.game-mode.on` | Evidence: **Conditional** | Risk: **Low** | Admin: no | Restart: no

Windows gives the focused game priority and holds back Windows Update restarts and driver installs while it runs.

**What it changes:** Sets HKCU\Software\Microsoft\GameBar\AutoGameModeEnabled = 1 (the Settings > Gaming > Game Mode switch).

**Benefit:** Fewer background interruptions during play.

**Drawbacks:** Some users report frame-time changes on specific builds; test with your game.

**Requires:** Windows build 15063+

## GPU

### NVIDIA: Low Latency Mode — On

`nvidia.low-latency.on` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Limits the number of frames the CPU prepares ahead of the GPU to one.

**What it changes:** Sets the global driver profile setting PRERENDERLIMIT (0x007BA09E) = 1, which NVIDIA Control Panel shows as Low Latency Mode "On". Games with NVIDIA Reflex (including Counter-Strike 2) override this with their own, better mechanism, so it only matters in games without Reflex.

**Benefit:** Lower input latency in GPU-bound games without Reflex.

**Drawbacks:** Can lower average FPS slightly in CPU-bound games.

**Requires:** GPU: NVIDIA

**References:** <https://www.nvidia.com/en-us/geforce/news/gfecnt/reflex-low-latency-platform/>

### NVIDIA: Power management mode — Prefer maximum performance

`nvidia.power.prefer-max` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Keeps the NVIDIA GPU at high clocks while a 3D application runs instead of lowering them under light load.

**What it changes:** Sets the global driver profile setting PREFERRED_PSTATE (0x1057EB71) = 1 (Prefer maximum performance), the same value NVIDIA Control Panel writes. Restoring returns the setting to what it was, or to the driver default if it was never changed.

**Benefit:** Avoids clock drops that can cause frame-time spikes in light or menu-heavy scenes.

**Drawbacks:** Higher power draw and temperature while 3D apps are open (including some launchers and browsers using the GPU).

**Requires:** GPU: NVIDIA

**References:** <https://github.com/NVIDIA/nvapi/blob/main/NvApiDriverSettings.h>

### NVIDIA: Shader cache size — Unlimited

`nvidia.shader-cache.unlimited` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: no

The driver keeps all compiled shaders instead of evicting old ones when the default size is reached.

**What it changes:** Sets the global driver profile setting PS_SHADERDISKCACHE_MAX_SIZE (0x00AC8497) = 0xFFFFFFFF (Unlimited). The cache lives in %LocalAppData%\NVIDIA\DXCache and GLCache.

**Benefit:** Fewer shader recompilations (stutter) when you switch between many games.

**Drawbacks:** The cache can grow to several GB. Cleanup can remove it.

**Requires:** GPU: NVIDIA

### NVIDIA: Threaded optimization — On (OpenGL)

`nvidia.threaded-optimization.on` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Lets the NVIDIA OpenGL driver use more CPU threads.

**What it changes:** Sets the global driver profile setting OGL_THREAD_CONTROL (0x20C1221E) = 1 (On). Affects OpenGL games only; DirectX and Vulkan games (including Counter-Strike 2) are not affected.

**Benefit:** Higher FPS in some CPU-limited OpenGL games (Minecraft Java and others).

**Drawbacks:** Some OpenGL titles stutter with it on; the default (Auto) decides per game.

**Requires:** GPU: NVIDIA

### NVIDIA: Vertical sync — Force off

`nvidia.vsync.force-off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

The driver ignores V-Sync requests from games.

**What it changes:** Sets the global driver profile setting VSYNCMODE (0x00A879CF) = 0x08416747 (Force off). Games can no longer turn V-Sync on.

**Benefit:** No V-Sync input latency, even in games that force it.

**Drawbacks:** Screen tearing. With G-SYNC, NVIDIA recommends V-Sync On in the control panel plus a frame cap instead.

**Requires:** GPU: NVIDIA

### Turn off hardware-accelerated GPU scheduling

`gpu.hags.off` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Windows schedules GPU work on the CPU, as before Windows 10 2004.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 1. Takes effect after restart.

**Benefit:** Can remove stutter in games or drivers that behave badly with HAGS.

**Drawbacks:** DLSS Frame Generation stops working.

**Requires:** Windows build 19041+; GPU: NVIDIA/AMD/Intel

**Conflicts with:** `gpu.hags.on`

### Turn off multiplane overlay (MPO)

`gpu.mpo.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: yes

Fixes flicker and stutter that some drivers show with multiplane overlays, mostly with several monitors or mixed refresh rates.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows\Dwm\OverlayTestMode = 5, the workaround published by NVIDIA support. The desktop compositor then stops using hardware overlay planes. Takes effect after restart.

**Benefit:** Removes MPO-related flicker, black flashes and desktop stutter when they occur.

**Drawbacks:** Slightly higher GPU work for windowed video and games on systems where MPO worked correctly. Only apply it if you see the problem.

**Requires:** GPU: NVIDIA/AMD/Intel

**References:** <https://nvidia.custhelp.com/app/answers/detail/a_id/5157>

### Turn on hardware-accelerated GPU scheduling

`gpu.hags.on` | Evidence: **Experimental** | Risk: **Low** | Admin: yes | Restart: yes

Lets the graphics card manage its own memory and scheduling queue instead of Windows doing it on the CPU.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode = 2 (the Settings > Display > Graphics switch). Needs Windows 10 2004 (build 19041) or newer and a WDDM 2.7 driver that supports it (NVIDIA GTX 10-series and newer, AMD RX 5000 and newer, Intel Arc). Takes effect after restart. Required for DLSS Frame Generation.

**Benefit:** Can lower CPU overhead and latency slightly on CPU-limited systems. Required for some features.

**Drawbacks:** Results vary by game and driver; some users see stutter with it on. Test both states.

**Requires:** Windows build 19041+; GPU: NVIDIA/AMD/Intel

**Conflicts with:** `gpu.hags.off`

**References:** <https://devblogs.microsoft.com/directx/hardware-accelerated-gpu-scheduling/>

## Mouse & Keyboard

### Fastest keyboard repeat (250 ms delay, ~30 repeats/s)

`input.keyboard.fast-repeat` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

A held key starts repeating sooner and repeats faster.

**What it changes:** Sets HKCU\Control Panel\Keyboard KeyboardDelay = "0" (about 250 ms, the shortest of four steps) and KeyboardSpeed = "31" (about 30 characters per second, the fastest), applied immediately with SPI_SETKEYBOARDDELAY and SPI_SETKEYBOARDSPEED. Exact effect: only auto-repeat timing changes; the time between pressing a key and the game seeing it does not change. Games read key down/up events, so this does not reduce input lag.

**Benefit:** Faster text navigation and deletion; snappier held-key repeats in menus.

**Drawbacks:** Easier to type repeated characters by accident.

### Pointer speed 6/11 (1:1, no scaling)

`input.mouse.speed-1to1` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Sets the Windows pointer speed slider to the middle notch, where one mouse count moves the pointer one pixel.

**What it changes:** Sets HKCU\Control Panel\Mouse\MouseSensitivity = "10" and applies it with SPI_SETMOUSESPEED. Exact effect: other notches multiply movement by a factor (for example 0.75 or 1.5) and skip or repeat pixels; 6/11 does neither. Adjust sensitivity with mouse DPI instead.

**Benefit:** No pixel skipping from Windows scaling.

**Drawbacks:** If you used a different speed, the pointer will feel faster or slower until you adjust DPI.

### Turn off Enhance pointer precision (mouse acceleration)

`input.mouse.precision-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

The pointer moves the same distance for the same hand movement, whatever the speed.

**What it changes:** Sets HKCU\Control Panel\Mouse MouseSpeed = "0", MouseThreshold1 = "0", MouseThreshold2 = "0" and applies them immediately with SystemParametersInfo(SPI_SETMOUSE). Exact effect: Windows stops multiplying pointer movement when you move the mouse fast. Games that read raw input (Counter-Strike 2, most modern shooters) are not affected either way; this matters on the desktop and in games that use the Windows cursor.

**Benefit:** Consistent, predictable aim in games that use the Windows pointer; easier muscle memory.

**Drawbacks:** On large or high-resolution screens you may need a higher pointer speed or mouse DPI to cross the screen.

### Turn off the Filter Keys shortcut (hold Right Shift 8 s)

`input.filterkeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Holding Right Shift for 8 seconds no longer turns on Filter Keys. Filter Keys itself stays available in Settings.

**What it changes:** Sets HKCU\Control Panel\Accessibility\Keyboard Response\Flags = "122" (default 126; clears FKF_HOTKEYACTIVE) and applies it with SPI_SETFILTERKEYS. Exact effect: when Filter Keys is on, Windows ignores brief or repeated keystrokes and slows repeat; that can make keys feel unresponsive in games. This only removes the accidental shortcut. It does not change Filter Keys if you use it on purpose.

**Benefit:** Filter Keys cannot turn on by accident while you hold Shift in a game.

**Drawbacks:** People who rely on the shortcut must enable Filter Keys in Settings > Ease of Access instead.

### Turn off the Sticky Keys shortcut (press Shift 5 times)

`input.stickykeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Pressing Shift five times no longer opens the Sticky Keys prompt and minimizes your game. Sticky Keys stays available in Settings.

**What it changes:** Sets HKCU\Control Panel\Accessibility\StickyKeys\Flags = "506" (default 510; clears SKF_HOTKEYACTIVE) and applies it with SPI_SETSTICKYKEYS.

**Benefit:** No accidental prompts that alt-tab you out of a game.

**Drawbacks:** People who rely on the shortcut must enable Sticky Keys in Settings instead.

### Turn off the Toggle Keys shortcut (hold Num Lock 5 s)

`input.togglekeys.shortcut-off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Holding Num Lock for 5 seconds no longer turns on Toggle Keys (beeps on Caps/Num/Scroll Lock).

**What it changes:** Sets HKCU\Control Panel\Accessibility\ToggleKeys\Flags = "58" (default 62; clears TKF_HOTKEYACTIVE) and applies it with SPI_SETTOGGLEKEYS.

**Benefit:** No accidental prompt during games.

**Drawbacks:** People who rely on the shortcut must enable Toggle Keys in Settings instead.

## Privacy

### Disable the telemetry service (DiagTrack)

`privacy.diagtrack.disabled` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

Stops the Connected User Experiences and Telemetry service from starting.

**What it changes:** Sets the DiagTrack service start type to Disabled. Takes full effect after restart.

**Benefit:** The service that uploads diagnostic data no longer runs.

**Drawbacks:** Windows feedback and some diagnostic features stop working. Windows updates can re-enable the service; OUROBOROS will show it as reverted.

**Depends on:** `privacy.telemetry.minimum`

### Set diagnostic data to the minimum level

`privacy.telemetry.minimum` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Limits the diagnostic data Windows sends to Microsoft. This is a privacy setting, not a performance setting.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection\AllowTelemetry = 0. Enterprise, Education and LTSC editions honor 0 (Security level); Home and Pro treat 0 as 1 (Required).

**Benefit:** Less diagnostic data leaves the PC.

**Drawbacks:** Some Windows Insider and troubleshooting features require higher levels.

**References:** <https://learn.microsoft.com/windows/privacy/configure-windows-diagnostic-data-in-your-organization>

### Turn off activity history

`privacy.activity-history.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Windows stops recording and uploading the apps and files you open.

**What it changes:** Sets the policies HKLM\SOFTWARE\Policies\Microsoft\Windows\System\PublishUserActivities = 0 and UploadUserActivities = 0.

**Benefit:** No activity timeline is stored or synced.

**Drawbacks:** Timeline / "continue where you left off" features stop working.

### Turn off tailored experiences

`privacy.tailored-experiences.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Microsoft stops using diagnostic data to personalize tips, ads and recommendations.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy\TailoredExperiencesWithDiagnosticDataEnabled = 0.

**Benefit:** Less personalization based on usage data.

**Drawbacks:** None for normal use.

### Turn off the advertising ID

`privacy.advertising-id.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Apps can no longer use your advertising ID to show personalized ads.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled = 0.

**Benefit:** Less cross-app ad tracking.

**Drawbacks:** Ads in apps become less relevant.

### Turn off Windows Error Reporting

`privacy.error-reporting.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Crash reports are no longer collected or sent to Microsoft.

**What it changes:** Sets HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting\Disabled = 1.

**Benefit:** No crash report uploads; less disk activity right after a crash.

**Drawbacks:** Microsoft cannot offer fixes for your crashes; local crash reports for troubleshooting are not created.

## Security & Updates

### Microsoft Defender: turn off real-time protection (policy)

`security.defender.realtime-off` | Evidence: **Conditional** | Risk: **High** | Admin: yes | Restart: no

Sets the policy that turns off Defender real-time scanning.

**What it changes:** Sets HKLM\SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection\DisableRealtimeMonitoring = 1. When Tamper Protection is on, Defender ignores this policy and OUROBOROS shows the tweak as not applied. OUROBOROS never tries to bypass Tamper Protection. To turn Tamper Protection off yourself: open Windows Security > Virus & threat protection > Manage settings > Tamper Protection > Off.

**Benefit:** Removes scanning overhead when launching programs and reading files.

**Drawbacks:** Malware is no longer blocked when it runs.

> **Security warning:** Without real-time protection, malicious files run without being blocked. Do not use this unless another antivirus protects this PC.

**Requires:** services: WinDefend

### Windows Firewall: turn off for all profiles

`security.firewall.off` | Evidence: **No measurable benefit** | Risk: **High** | Admin: yes | Restart: no

Turns off Windows Defender Firewall for domain, private and public networks.

**What it changes:** Sets EnableFirewall = 0 under HKLM\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\{DomainProfile,StandardProfile,PublicProfile}. The firewall has no measurable cost for games on a home network.

**Benefit:** None for performance. Only useful when another firewall replaces it.

**Drawbacks:** Every listening service on this PC becomes reachable from the network.

> **Security warning:** With the firewall off, any device on the same network (including public Wi-Fi) can reach services on this PC. There is no performance gain.

**Requires:** services: mpssvc

### Windows Update: ask before downloading

`security.update.notify-only` | Evidence: **No performance claim** | Risk: **Medium** | Admin: yes | Restart: no

Windows Update notifies you about updates instead of downloading and installing them automatically.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\AUOptions = 2 (notify for download and install).

**Benefit:** Updates never download in the middle of a game.

**Drawbacks:** You must install updates yourself. Delayed security updates leave known vulnerabilities open.

> **Security warning:** Security updates fix vulnerabilities that are actively exploited. If you turn this on, check Windows Update at least once a week.

**Requires:** services: wuauserv

**Conflicts with:** `security.update.off`

### Windows Update: turn off automatic updates

`security.update.off` | Evidence: **No performance claim** | Risk: **High** | Admin: yes | Restart: no

Windows stops checking for and installing updates automatically.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU\NoAutoUpdate = 1. Manual checks in Settings still work.

**Benefit:** No update activity at all unless you start it.

**Drawbacks:** The PC stops receiving security fixes unless you check manually.

> **Security warning:** An unpatched PC is vulnerable to known attacks, including attacks that need no action from you. Only use this if you have a plan to update manually.

**Requires:** services: wuauserv

**Conflicts with:** `security.update.notify-only`

## USB & HID

### Turn off USB selective suspend

`usb.selective-suspend.off` | Evidence: **Conditional** | Risk: **Low** | Admin: yes | Restart: no

Windows stops putting idle USB devices into a low-power state on the current power plan.

**What it changes:** Sets the active power plan setting USB selective suspend (subgroup 2a737441-1930-4402-8d77-b2bebba308a3, setting 48e6b7a6-50f5-4782-a5d4-53bb8f07e226) to Disabled for both plugged-in and battery. Mice and keyboards in use rarely suspend; the setting mainly affects idle devices such as audio interfaces, controllers and hubs.

**Benefit:** Avoids wake-up delays or dropouts of USB devices that suspend while idle.

**Drawbacks:** Slightly higher power use, mostly relevant on laptops. Applies to the active power plan only.

**References:** <https://learn.microsoft.com/windows-hardware/drivers/usbcon/usb-selective-suspend>

## Windows

### Remove menu open delay

`win.menu-delay.zero` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Cascading menus open immediately instead of after the default 400 ms hover delay.

**What it changes:** Sets HKCU\Control Panel\Desktop\MenuShowDelay = "0" (string). Applies after sign-out.

**Benefit:** The desktop feels more responsive.

**Drawbacks:** Menus may open when you only pass over them.

### Stop Store apps from running in the background

`win.background-apps.off` | Evidence: **Conditional** | Risk: **Low** | Admin: no | Restart: no

Prevents Microsoft Store (UWP) apps from running in the background for the current user. Desktop programs are not affected.

**What it changes:** Sets HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\GlobalUserDisabled = 1, the same switch as Settings > Privacy > Background apps on Windows 10.

**Benefit:** Fewer background processes from Store apps.

**Drawbacks:** Store apps (Mail, Calendar, some chat apps) stop showing live notifications until opened.

### Turn off Fast Startup

`win.fast-startup.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: yes

Makes Shut down perform a full shutdown instead of a partial hibernation of the kernel.

**What it changes:** Sets HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0. With Fast Startup on, drivers and the kernel session survive shutdown, so stale driver state can persist until a real restart.

**Benefit:** Every boot starts with fresh driver state; driver and BIOS setting changes apply after shutdown, not only after restart.

**Drawbacks:** Cold boot takes a few seconds longer.

### Turn off News and Interests (Windows 10)

`win.news-interests.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Removes the weather and news widget from the Windows 10 taskbar.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Feeds\EnableFeeds = 0. Windows 10 only.

**Benefit:** Removes a background web view that periodically refreshes content.

**Drawbacks:** No taskbar weather/news.

**Requires:** Windows build up to 19045

### Turn off Start and lock screen suggestions

`win.start-suggestions.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Hides suggested apps in Start, tips on the lock screen and silent installation of suggested apps for the current user.

**What it changes:** Writes three per-user values under HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager: SystemPaneSuggestionsEnabled = 0, SubscribedContent-338388Enabled = 0, SilentInstalledAppsEnabled = 0.

**Benefit:** Cleaner Start menu, no surprise app installs.

**Drawbacks:** You stop seeing Windows tips.

### Turn off web results in Start search

`win.web-search.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Start menu search shows only local results instead of sending what you type to Bing.

**What it changes:** Sets HKCU\Software\Policies\Microsoft\Windows\Explorer\DisableSearchBoxSuggestions = 1 and HKCU\Software\Microsoft\Windows\CurrentVersion\Search\BingSearchEnabled = 0. Takes effect after Explorer restarts or you sign out.

**Benefit:** Faster, local-only search results; typed text is not sent online.

**Drawbacks:** No web suggestions in Start.

### Turn off Widgets (Windows 11)

`win.widgets.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Disables the Windows 11 Widgets board and its taskbar button.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Dsh\AllowNewsAndInterests = 0. Windows 11 only.

**Benefit:** The Widgets web host no longer runs in the background.

**Drawbacks:** No Widgets board.

**Requires:** Windows build 22000+

### Turn off Windows consumer features

`win.consumer-features.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: yes | Restart: no

Stops Windows from installing promoted third-party apps and showing app suggestions for new user profiles.

**What it changes:** Sets the policy HKLM\SOFTWARE\Policies\Microsoft\Windows\CloudContent\DisableWindowsConsumerFeatures = 1. Microsoft documents that this policy only takes effect on Enterprise and Education editions (including LTSC/IoT Enterprise).

**Benefit:** Fewer unwanted app installs and Start menu promotions.

**Drawbacks:** None for normal use. Has no effect on Home and Pro editions.

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-experience#allowwindowsconsumerfeatures>

### Turn off Windows Copilot

`win.copilot.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Hides and disables the built-in Windows Copilot sidebar for the current user.

**What it changes:** Sets the per-user policy HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot\TurnOffWindowsCopilot = 1. Newer Copilot app builds distributed through the Store may ignore this policy; uninstall the app for those.

**Benefit:** Removes an AI feature you may not want.

**Drawbacks:** Copilot is unavailable until you restore this setting.

**Requires:** Windows build 19045+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#turnoffwindowscopilot>

### Turn off Windows Recall snapshots

`win.recall.off` | Evidence: **No performance claim** | Risk: **Low** | Admin: no | Restart: no

Stops Windows Recall from saving screen snapshots on Copilot+ PCs.

**What it changes:** Sets the per-user policy HKCU\Software\Policies\Microsoft\Windows\WindowsAI\DisableAIDataAnalysis = 1. Recall exists only on Windows 11 24H2 (build 26100) and newer on Copilot+ hardware.

**Benefit:** No screen snapshots are stored on disk.

**Drawbacks:** Recall search stops working.

**Requires:** Windows build 26100+

**References:** <https://learn.microsoft.com/windows/client-management/mdm/policy-csp-windowsai#disableaidataanalysis>

