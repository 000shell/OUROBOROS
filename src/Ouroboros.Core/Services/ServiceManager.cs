using System.ServiceProcess;
using System.Text.Json;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Services;

public sealed class ServiceKnowledge
{
    public required string Name { get; init; }
    public string Purpose { get; init; } = "";
    public string Required { get; init; } = "Unknown";   // Required / Recommended / Optional / Unknown
    public string Gaming { get; init; } = "Unknown";     // None / Low / Medium / Unknown
    public string Recommended { get; init; } = "Keep default";
    public string SideEffects { get; init; } = "";
    public bool Protected { get; init; }
    /// <summary>Never offered for turning off, but a change made by an older version can still be restored.</summary>
    public bool KeepOn { get; init; }
}

public sealed record ServiceRow(
    string Name, string DisplayName, string Status, string StartType, ServiceKnowledge Info, bool Modified);

/// <summary>
/// Services manager (spec 10.3). Each change is a generated tweak with id "svc:{name}:{startType}", so the
/// engine snapshots the original start type, detects conflicts with database tweaks and restores it.
/// </summary>
public static class ServiceManager
{
    public const string Prefix = "svc:";
    private static readonly Lazy<Dictionary<string, ServiceKnowledge>> Catalog = new(() =>
    {
        using var s = typeof(ServiceManager).Assembly.GetManifestResourceStream("Ouroboros.Data.services.json")!;
        return JsonSerializer.Deserialize<List<ServiceKnowledge>>(s, TweakJson.Options)!
            .ToDictionary(k => k.Name, StringComparer.OrdinalIgnoreCase);
    });

    public static ServiceKnowledge Knowledge(string name) =>
        Catalog.Value.TryGetValue(name, out var k) ? k
        : name.Contains('_') && Catalog.Value.TryGetValue(name[..name.LastIndexOf('_')], out var pu) ? pu // per-user services: Name_abc12
        : new ServiceKnowledge { Name = name, Purpose = "No OUROBOROS description yet. Search the service name before changing it." };

    /// <summary>Win32 services only; kernel drivers are never listed.</summary>
    public static List<ServiceRow> List(ISystemAccess sys, ISet<string> modified)
    {
        var rows = new List<ServiceRow>();
        foreach (var sc in ServiceController.GetServices())
        {
            using (sc)
            {
                string status;
                try { status = sc.Status.ToString(); } catch { status = "Unknown"; }
                // Per-user services (Name_abc12) are copies of a template; Windows only accepts start type changes on the template.
                var name = sc.ServiceName;
                var cut = name.LastIndexOf('_');
                if (cut > 0 && sys.GetServiceStartType(name[..cut]) is not null) name = name[..cut];
                rows.Add(new(name, sc.DisplayName, status, sys.GetServiceStartType(name) ?? "Unknown",
                    Knowledge(name), modified.Contains(name)));
            }
        }
        return rows.OrderBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Stock services that do not exist here (spec 10.3: detect missing services on modified Windows).</summary>
    public static List<string> MissingKnown(ISystemAccess sys) =>
        Catalog.Value.Keys.Where(n => sys.GetServiceStartType(n) is null).Order().ToList();

    public static string Id(string service, string startType) => $"{Prefix}{service}:{startType}";

    public static TweakDefinition? FromId(string id)
    {
        if (!id.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var parts = id[Prefix.Length..].Split(':');
        if (parts.Length != 2) return null;
        var (name, type) = (parts[0], parts[1]);
        if (BlockReason(name, type) is not null) return null; // also when asked from the command line
        var k = Knowledge(name);
        return new TweakDefinition
        {
            Id = id,
            Name = $"Service {name}: {type}",
            Category = "Services",
            Description = $"Sets the start type of '{name}' to {type}. {k.Purpose}",
            Technical = $"Changes the service start type with ChangeServiceConfig. The previous start type is stored and restored on undo. Takes effect at the next start of the service or restart.",
            SideEffects = k.SideEffects,
            Risk = k.Required == "Required" ? Risk.High : k.Required == "Recommended" ? Risk.Medium : Risk.Low,
            Evidence = Evidence.Conditional,
            RequiresRestart = true,
            Actions = [new TweakAction { Type = ActionType.Service, Service = name, StartType = type }]
        };
    }

    /// <summary>Protected services can never be disabled from OUROBOROS.</summary>
    public static string? BlockReason(string name, string startType)
    {
        var k = Knowledge(name);
        if (k.Protected && startType is "Disabled" or "Manual")
            return $"'{name}' is protected: Windows or its security depends on it. OUROBOROS does not change it.";
        return null;
    }
}
