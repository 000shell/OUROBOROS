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

