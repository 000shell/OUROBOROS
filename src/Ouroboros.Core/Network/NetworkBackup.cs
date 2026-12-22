using System.Text.Json;
using Microsoft.Win32;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Network;

public sealed class AdapterBackup
{
    public string Id { get; init; } = "";
    public string? DeviceId { get; init; }
    public string Model { get; init; } = "";
    /// <summary>"ipv4|ipv6" fixed servers; null = automatic.</summary>
    public string? Dns { get; init; }
    /// <summary>Addresses typed in by hand. Kept for the user to read: restoring them on another network would cut the connection.</summary>
    public string[] FixedIp { get; init; } = [];
    public Dictionary<string, string> Options { get; init; } = [];
}

/// <summary>Network configuration of this PC in one file: DNS, advanced adapter options and TCP auto-tuning. Contains no Wi-Fi passwords.</summary>
public sealed class NetworkBackup
{
    public DateTime CreatedUtc { get; init; }
    public string? AutoTuning { get; init; }
    public List<AdapterBackup> Adapters { get; init; } = [];

    public sealed record Difference(string Adapter, string Setting, string? Now, string? Saved, Action Write);

    private const string Interfaces = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";

    private static IEnumerable<(string Sub, RegistryKey Key)> PhysicalAdapters()
    {
        using var cls = Registry.LocalMachine.OpenSubKey(ActiveAdapter.NetClass);
        foreach (var sub in cls?.GetSubKeyNames().Where(n => n.Length == 4 && n.All(char.IsDigit)) ?? [])
        {
            using var k = cls!.OpenSubKey(sub);
            if (k?.GetValue("Characteristics") is int c && (c & 0x4) != 0 && Guid.TryParse(k.GetValue("NetCfgInstanceId")?.ToString(), out _)) yield return (sub, k);
        }
    }

    private static Dictionary<string, string> ReadOptions(RegistryKey k)
    {
        using var p = k.OpenSubKey(@"Ndi\params");
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // NetworkAddress is a hand-typed hardware address: personal, and not a performance option.
        foreach (var name in p?.GetSubKeyNames().Where(n => !n.Equals("NetworkAddress", StringComparison.OrdinalIgnoreCase)) ?? [])
            if (k.GetValue(name) is string v) d[name] = v;
        return d;
    }

    public static NetworkBackup Capture()
    {
        var list = new List<AdapterBackup>();
        foreach (var (_, k) in PhysicalAdapters())
        {
            var id = k.GetValue("NetCfgInstanceId")!.ToString()!;
            using var ip = Registry.LocalMachine.OpenSubKey(Interfaces + id);
            string[] Lines(string name) => (ip?.GetValue(name) as string[] ?? []).Where(s => s.Length > 0 && s != "0.0.0.0").ToArray();
            list.Add(new()
            {
                Id = id, DeviceId = k.GetValue("DeviceInstanceID")?.ToString(), Model = k.GetValue("DriverDesc")?.ToString() ?? "",
                Dns = DnsServers.Read(id), Options = ReadOptions(k),
                FixedIp = ip?.GetValue("EnableDHCP") is 0 ? [.. Lines("IPAddress"), .. Lines("SubnetMask"), .. Lines("DefaultGateway")] : []
            });
        }
        return new() { CreatedUtc = DateTime.UtcNow, AutoTuning = TcpSettings.Read("autotuning"), Adapters = list };
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));

    public static NetworkBackup Load(string path)
    {
        try { return JsonSerializer.Deserialize<NetworkBackup>(File.ReadAllText(path)) ?? throw new InvalidDataException("This is not a network backup."); }
        catch (JsonException) { throw new InvalidDataException("This is not a network backup."); }
    }

    /// <summary>
    /// What would change to get back to this backup. After Windows resets the network the adapter gets a new id, so it is
    /// matched by its device. An option is only offered when the driver installed now still has it and accepts the value.
    /// </summary>
    public List<Difference> Differences()
    {
        var list = new List<Difference>();
        foreach (var (sub, k) in PhysicalAdapters())
        {
            var id = k.GetValue("NetCfgInstanceId")!.ToString()!;
            var device = k.GetValue("DeviceInstanceID")?.ToString();
            if (Adapters.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase) || (device is not null && device.Equals(a.DeviceId, StringComparison.OrdinalIgnoreCase))) is not { } saved) continue;
            var dns = DnsServers.Read(id);
            if (dns != saved.Dns) list.Add(new(saved.Model, "DNS", dns, saved.Dns, () => DnsServers.Write(id, saved.Dns ?? "|")));
            var now = ReadOptions(k);
            foreach (var (name, value) in saved.Options)
            {
                if (!now.TryGetValue(name, out var cur) || cur == value || !Accepts(k, name, value)) continue;
                list.Add(new(saved.Model, name, cur, value, () => LiveSystemAccess.Instance.WriteValue($@"HKLM\{ActiveAdapter.NetClass}\{sub}", name, "String", value)));
            }
        }
        var tuning = TcpSettings.Read("autotuning");
        if (AutoTuning is not null && tuning is not null && tuning != AutoTuning) list.Add(new("TCP", "Auto-Tuning", tuning, AutoTuning, () => TcpSettings.Write("autotuning", AutoTuning)));
        return list;
    }

    /// <summary>The driver's own rules: a listed choice, or a number inside its range.</summary>
    private static bool Accepts(RegistryKey k, string name, string value)
    {
        using var p = k.OpenSubKey($@"Ndi\params\{name}");
        using var e = p?.OpenSubKey("enum");
        if (e is not null) return e.GetValueNames().Contains(value, StringComparer.OrdinalIgnoreCase);
        return long.TryParse(value, out var v) && long.TryParse(p?.GetValue("min")?.ToString(), out var min) && long.TryParse(p?.GetValue("max")?.ToString(), out var max) && v >= min && v <= max;
    }
}
