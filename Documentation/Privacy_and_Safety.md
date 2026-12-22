# Privacy and safety

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/Privacy_and_Safety.md)

## Your data
- OUROBOROS has no account and sends no telemetry, usage data or crash reports.
- It uses the network only when you start a test on the Network page, or when you open a link or a Microsoft Store page. The tests contact your router, Cloudflare (1.1.1.1), Valve (the public server list and its game servers) and, in the DNS comparison, your current DNS, Cloudflare, Google and Quad9 with the names of 8 well-known sites. Like any connection, they can see your IP address.
- If you choose another DNS service, that company sees the names of the sites you open, instead of your current one.
- Network backups stay on your PC. They contain DNS servers, network card options and a fixed IP address if you use one, never Wi-Fi passwords.
- Everything it saves stays on your PC, in `%LocalAppData%\OUROBOROS`: applied changes with their original values, snapshots, history, removed apps, settings and logs. Logs can contain folder and device names; read them before sending them to someone.
- A profile file contains only the names of tweaks.

## What to expect
- OUROBOROS changes Windows settings. It stores the original value of each one and can put it back.
- Three things cannot be undone: files deleted in Cleanup, what a removed app had saved, and changes made by other programs.
- Results depend on the PC. OUROBOROS shows a gain only when it was measured, and most settings do not raise FPS.
- Keep a backup of important files before changing any system.
- OUROBOROS is not made or endorsed by Microsoft, NVIDIA, AMD or Intel.

## Before you uninstall
Open the Restore Center and choose *Restore everything* if you want the original settings back.
