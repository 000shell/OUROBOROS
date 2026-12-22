using Microsoft.Win32;

namespace Ouroboros.Core.Detection;

public sealed class WindowsProfile
{
    public string ProductName { get; set; } = "";
    public string Edition { get; set; } = "";
    public string DisplayVersion { get; set; } = "";
    public int Build { get; set; }
    public int Ubr { get; set; }
    public bool IsWindows11 => Build >= 22000;
    public bool BuildSupported => Build >= 17763;
    public List<string> CustomizationSignals { get; } = [];
    public List<string> MissingServices { get; } = [];
    public List<string> MissingComponents { get; } = [];
    public int PolicyValueCount { get; set; }
    public bool IsCustomized => CustomizationSignals.Count > 0 || MissingServices.Count > 2;
    public string Verdict => IsCustomized
        ? "Modified Windows installation detected. OUROBOROS checks every service, key and component before using it."
        : "No sign of a modified Windows installation.";
}

/// <summary>Detects original vs customized/debloated Windows (spec 4). Never infers from edition alone.</summary>
public static class WindowsDetector
{
    // Services present on a stock Windows 10/11 install. Missing ones point to a debloated build.
    internal static readonly string[] StockServices =
    [
        "wuauserv", "UsoSvc", "BITS", "WinDefend", "mpssvc", "wscsvc", "WSearch", "SysMain", "DiagTrack",
        "Spooler", "AppXSvc", "ClipSVC", "InstallService", "Audiosrv", "Dhcp", "Dnscache", "EventLog",
        "Schedule", "Winmgmt", "TrustedInstaller", "msiserver", "WerSvc", "BFE", "CryptSvc", "TokenBroker"
    ];

    private static readonly string[] DistroMarkers =
        ["KernelOS", "Atlas", "ReviOS", "Revision", "Ghost Spectre", "Tiny10", "Tiny11", "AME", "XOS", "Ggos", "Superlite", "NTLite"];

    /// <summary>Whole words only: "AME" must not match an owner called James.</summary>
    internal static bool NamesDistro(string text) => DistroMarkers.Any(m =>
        System.Text.RegularExpressions.Regex.IsMatch(text, $@"(?<![\p{{L}}\d]){System.Text.RegularExpressions.Regex.Escape(m)}(?!\p{{L}})",
            m == "AME" ? System.Text.RegularExpressions.RegexOptions.None : System.Text.RegularExpressions.RegexOptions.IgnoreCase));

    public static WindowsProfile Detect(Func<string, bool>? serviceExists = null)
    {
        serviceExists ??= s => TryOpen(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\{s}") is { } k && Dispose(k);
        var w = new WindowsProfile();
        using (var cv = TryOpen(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            w.ProductName = cv?.GetValue("ProductName") as string ?? "Windows";
            w.Edition = cv?.GetValue("EditionID") as string ?? "";
            w.DisplayVersion = cv?.GetValue("DisplayVersion") as string ?? cv?.GetValue("ReleaseId") as string ?? "";
            w.Build = int.TryParse(cv?.GetValue("CurrentBuildNumber") as string, out var b) ? b : Environment.OSVersion.Version.Build;
            w.Ubr = cv?.GetValue("UBR") is int u ? u : 0;
            // Windows 11 still reports "Windows 10" in ProductName.
            if (w.IsWindows11) w.ProductName = w.ProductName.Replace("Windows 10", "Windows 11");
            foreach (var field in new[] { "RegisteredOwner", "RegisteredOrganization" })
                if (cv?.GetValue(field) is string s && NamesDistro(s))
                    w.CustomizationSignals.Add($"{field} names a custom build: \"{s}\"");
        }
        foreach (var k in new[] { @"SOFTWARE\AtlasOS", @"SOFTWARE\Revision", @"SOFTWARE\ReviOS" })
            if (TryOpen(Registry.LocalMachine, k) is { } key) { key.Dispose(); w.CustomizationSignals.Add($"Registry key HKLM\\{k} exists"); }

        foreach (var s in StockServices)
            if (!serviceExists(s)) w.MissingServices.Add(s);
        if (w.MissingServices.Count > 0)
            w.CustomizationSignals.Add($"{w.MissingServices.Count} standard services are missing");

        if (!HasPackage("Microsoft.WindowsStore")) w.MissingComponents.Add("Microsoft Store");
        if (!File.Exists(Path.Combine(Environment.SystemDirectory, "SecHealthUI.exe")) && !HasPackage("Microsoft.SecHealthUI"))
            w.MissingComponents.Add("Windows Security app");
        if (!serviceExists("WinDefend")) w.MissingComponents.Add("Microsoft Defender Antivirus");
        if (!serviceExists("wuauserv")) w.MissingComponents.Add("Windows Update");
        if (!HasPackage("Microsoft.Windows.Photos")) w.MissingComponents.Add("Photos app");

        w.PolicyValueCount = CountValues(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft", 0);
        if (w.PolicyValueCount > 40)
            w.CustomizationSignals.Add($"{w.PolicyValueCount} policy values under HKLM\\SOFTWARE\\Policies\\Microsoft (stock installs have few)");
        if (!w.BuildSupported)
            w.CustomizationSignals.Add($"Build {w.Build} is older than the oldest supported build (17763)");
        return w;
    }

    private static bool Dispose(RegistryKey k) { k.Dispose(); return true; }

    private static bool HasPackage(string familyPrefix)
    {
        using var k = TryOpen(Registry.ClassesRoot, @"Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\PackageRepository\Packages");
        return k?.GetSubKeyNames().Any(n => n.StartsWith(familyPrefix + "_", StringComparison.OrdinalIgnoreCase)) ?? false;
    }

    /// <summary>
    /// Opens a key read-only, or returns null when it is missing or this user may not read it. Stock Windows has
    /// such keys, for example HKLM\SOFTWARE\Policies\Microsoft\Windows\IPSec\Policy, which only SYSTEM and
    /// administrators can open. Detection runs without admin rights, so it must skip them instead of failing.
    /// </summary>
    internal static RegistryKey? TryOpen(RegistryKey root, string path)
    {
        try { return root.OpenSubKey(path); }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return null; }
    }

    /// <summary>Counts values below <paramref name="path"/>. Keys this user cannot read count as zero.</summary>
    internal static int CountValues(RegistryKey root, string path, int depth)
    {
        using var k = TryOpen(root, path);
        if (k is null || depth > 6) return 0;
        try { return k.ValueCount + k.GetSubKeyNames().Sum(s => CountValues(root, $@"{path}\{s}", depth + 1)); }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return 0; }
    }
}
