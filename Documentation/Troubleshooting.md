# Troubleshooting

**English** | [Português (Brasil)](https://github.com/000shell/OUROBOROS/blob/main/Documentation/pt-BR/Troubleshooting.md)

**"OUROBOROS could not start: Requested registry access is not allowed".**
Fixed in 0.3.1; update from the Releases page. In 0.3.0, OUROBOROS failed to start without administrator rights
when Windows had a registry key only administrators can read (`HKLM\SOFTWARE\Policies\Microsoft\Windows\IPSec\Policy`,
created by Windows itself). Your PC is fine and nothing was changed. If you cannot update yet, right-click the
OUROBOROS shortcut and choose *Run as administrator*, or set it permanently in *Properties → Compatibility →
Run this program as an administrator*.

**OUROBOROS shows another error at start.**
Without admin rights the dialog offers *Restart as administrator*. If it still fails as administrator, open an
issue and attach the log (see **Logs** below).

**SmartScreen says "Windows protected your PC".**
Releases are not code-signed. Verify the SHA-256 hash first (see the Installation Guide), then *More info → Run anyway*.

**A change says "Verification failed".**
Windows or a policy put the old value back immediately. Common causes: Tamper Protection (Defender settings),
Group Policy from an organization, or a protection tool. OUROBOROS rolled the change back; nothing was left half-applied.

**"Reverted by Windows — reapply?" appears.**
A Windows update or another tool reset the setting. Open the Restore Center and press *Reapply*, or *Restore* to
forget the change. If it is reverted again immediately, something enforces the original value.

**A tweak is hidden or "Not detected".**
On the *Tweak Database* page, choose *Not available* and hover the button of an option to read the reason. On modified Windows builds,
services and components are often removed; OUROBOROS then hides the tweaks that need them.

**Restore point not created.**
Windows creates at most one restore point every 24 hours by default and silently skips others. System Protection
may also be off for drive C: (Control Panel → System → System Protection). Changes can still be undone from the
Restore Center.

**I turned off Defender, the firewall or Windows Update with an older version.**
Those controls were removed in 0.4.1. Open the Restore Center and press *Restore* next to the change to put the
original value back.

**OUROBOROS warns that it runs as another user.**
You opened it from a standard account with an administrator's password. Settings that belong to one person (mouse,
Start menu, privacy) change for the person signed in and take effect after signing out. Cleanup and the Apps page only
work for the administrator account.

**Cleanup skipped files.**
Files in use are skipped instead of closing programs. Close the browser or game and scan again.

**OUROBOROS was interrupted during a change.**
On the next start it offers to restore the original values recorded in the journal. Accept unless you know the
change completed.

**Logs.**
`%LocalAppData%\OUROBOROS\logs\ouroboros-YYYYMMDD.log`. History of every change: `history.jsonl` in the same folder.

**Reporting a bug.**
Open an issue on GitHub with the log lines and the name of the option. Remove anything personal first.
