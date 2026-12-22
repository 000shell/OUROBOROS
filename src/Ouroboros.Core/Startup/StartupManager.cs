using System.Diagnostics;
using System.Text;
using Microsoft.Win32;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Startup;

public sealed record StartupEntry(
    string Name, string Command, string ExecutablePath, string Publisher, string Location,
    string ApprovedPath, bool Enabled, bool SecurityRelated)
{
    public string Status => Enabled ? "Enabled" : "Disabled";
}

/// <summary>
/// Startup manager (spec 10.4). Uses the same StartupApproved switch as Task Manager, so entries are never
/// deleted and Windows itself shows the same state. Each toggle is a generated tweak with a stored original.
/// </summary>
public static class StartupManager
{
    public const string Prefix = "startup:";
    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";
    private const string Enable = "020000000000000000000000";
    private const string Disable = "030000000000000000000000";

    private static readonly string[] SecurityMarkers =
        ["SecurityHealth", "Defender", "MsMpEng", "Malwarebytes", "Kaspersky", "Avast", "AVG", "ESET", "Bitdefender", "Norton", "McAfee", "Sophos", "Trend Micro", "Webroot"];

    private static IEnumerable<(string Hive, string RunKey, string ApprovedSub, RegistryView View)> RunSources()
    {
        yield return ("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Run", "Run", RegistryView.Registry64);
        yield return ("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Run", RegistryView.Registry64);
        yield return ("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Run32", RegistryView.Registry32);
    }

    public static List<StartupEntry> List(ISystemAccess sys)
    {
        var list = new List<StartupEntry>();
        foreach (var (hive, runKey, approvedSub, view) in RunSources())
        {
            var other = hive == "HKCU" ? SignedInUser.Sid : null;
            using var root = RegistryKey.OpenBaseKey(other is not null ? RegistryHive.Users : hive == "HKCU" ? RegistryHive.CurrentUser : RegistryHive.LocalMachine, view);
            using var k = root.OpenSubKey(other is not null ? $@"{other}\{runKey}" : runKey);
            if (k is null) continue;
            foreach (var name in k.GetValueNames().Where(n => n.Length > 0))
            {
                var cmd = k.GetValue(name)?.ToString() ?? "";
                var label = $"{hive} {(view == RegistryView.Registry32 ? "Run (32-bit)" : "Run")}";
                list.Add(Make(sys, name, cmd, label, $@"{hive}\{Approved}\{approvedSub}"));
            }
        }
        foreach (var (folder, hive) in new[]
                 {
                     (UserStartupFolder(sys), "HKCU"),
                     (Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "HKLM")
                 })
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var f in Directory.EnumerateFiles(folder).Where(f => !f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
                list.Add(Make(sys, Path.GetFileName(f), f, $"{(hive == "HKCU" ? "User" : "All users")} Startup folder",
                    $@"{hive}\{Approved}\StartupFolder"));
        }
        return list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Of the signed-in person, also when OUROBOROS runs as another administrator.</summary>
    private static string UserStartupFolder(ISystemAccess sys) =>
        SignedInUser.Sid is null ? Environment.GetFolderPath(Environment.SpecialFolder.Startup)
        : sys.ReadValue(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders", "Startup")?.Data ?? "";

    private static StartupEntry Make(ISystemAccess sys, string name, string cmd, string location, string approvedPath)
    {
        var exe = ExtractExecutable(cmd);
        string publisher = "Unknown";
        try { if (File.Exists(exe)) publisher = FileVersionInfo.GetVersionInfo(exe).CompanyName?.Trim() is { Length: > 0 } c ? c : "Unknown"; }
        catch { /* unreadable file: keep Unknown */ }
        var state = sys.ReadValue(approvedPath, name);
        var enabled = state is null || state.Data.Length < 2 || Convert.ToByte(state.Data[..2], 16) % 2 == 0;
        var security = SecurityMarkers.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase)
                                             || exe.Contains(m, StringComparison.OrdinalIgnoreCase)
                                             || publisher.Contains(m, StringComparison.OrdinalIgnoreCase));
        return new(name, cmd, exe, publisher, location, approvedPath, enabled, security);
    }

    /// <summary>Gets the program path out of a Run command line: quoted path, or text up to the first ".exe".</summary>
    public static string ExtractExecutable(string command)
    {
        var c = Environment.ExpandEnvironmentVariables(command.Trim());
        if (c.StartsWith('"'))
        {
            var end = c.IndexOf('"', 1);
            return end > 1 ? c[1..end] : c.Trim('"');
        }
        var i = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return i > 0 ? c[..(i + 4)] : c.Split(' ')[0];
    }

    public static string Id(StartupEntry e, bool enable) =>
        Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{e.ApprovedPath}|{e.Name}|{(enable ? 1 : 0)}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static TweakDefinition? FromId(string id)
    {
        if (!id.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        string decoded;
        try
        {
            var b = id[Prefix.Length..].Replace('-', '+').Replace('_', '/');
            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(b.PadRight(b.Length + (4 - b.Length % 4) % 4, '=')));
        }
        catch (FormatException) { return null; }
        // Path | name | flag. A program name may itself contain '|'.
        int first = decoded.IndexOf('|'), last = decoded.LastIndexOf('|');
        if (first < 0 || last <= first) return null;
        string[] parts = [decoded[..first], decoded[(first + 1)..last], decoded[(last + 1)..]];
        // The id comes from disk: only the StartupApproved switches may be written.
        if (!new[] { "HKCU", "HKLM" }.Any(h => new[] { "Run", "Run32", "StartupFolder" }.Any(s => parts[0].Equals($@"{h}\{Approved}\{s}", StringComparison.OrdinalIgnoreCase)))) return null;
        var enable = parts[2] == "1";
        return new TweakDefinition
        {
            Id = id,
            Name = $"Startup: {(enable ? "enable" : "disable")} {parts[1]}",
            Category = "Startup",
            Description = $"{(enable ? "Lets" : "Stops")} '{parts[1]}' {(enable ? "start" : "from starting")} when you sign in. The entry itself is kept.",
            Technical = $@"Writes the StartupApproved flag at {parts[0]}\{parts[1]} (the same switch Task Manager uses). Restoring puts back the previous flag.",
            Risk = Risk.Low,
            Evidence = Evidence.Conditional,
            RequiresAdmin = parts[0].StartsWith("HKLM", StringComparison.OrdinalIgnoreCase),
            Actions = [new TweakAction { Type = ActionType.Registry, Path = parts[0], Name = parts[1], Kind = "Binary",
                Value = System.Text.Json.JsonSerializer.SerializeToElement(enable ? Enable : Disable) }]
        };
    }
}
