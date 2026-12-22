using System.Text.Json;

namespace Ouroboros.Core.Tweaks;

public static class TweakRepository
{
    private static readonly string[] Kinds = ["DWord", "QWord", "String", "ExpandString", "MultiString", "Binary", "Delete"];
    private static readonly string[] StartTypes = ["Boot", "System", "Automatic", "AutomaticDelayed", "Manual", "Disabled"];

    /// <summary>Loads every tweak JSON embedded under Data/Tweaks. Each file holds an array of tweaks.</summary>
    public static List<TweakDefinition> LoadBuiltIn()
    {
        var asm = typeof(TweakRepository).Assembly;
        var all = new List<TweakDefinition>();
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Ouroboros.Data.Tweaks", StringComparison.Ordinal)).Order())
        {
            using var s = asm.GetManifestResourceStream(name)!;
            all.AddRange(JsonSerializer.Deserialize<List<TweakDefinition>>(s, TweakJson.Options)
                         ?? throw new InvalidDataException($"{name} is empty."));
        }
        var errors = Validate(all);
        if (errors.Count > 0) throw new InvalidDataException("Tweak database is invalid:\n" + string.Join("\n", errors));
        return all;
    }

    private static string Wanted(TweakAction a) => a.Type == ActionType.Service ? a.StartType ?? "" : a.Kind == "Delete" ? "(delete)" : a.Value?.ToString() ?? "";

    /// <summary>Spec 29: every tweak passes validation before it enters the database.</summary>
    public static List<string> Validate(IReadOnlyList<TweakDefinition> tweaks)
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tweaks)
        {
            if (!ids.Add(t.Id)) errors.Add($"{t.Id}: duplicate id");
            if (t.Actions.Count == 0) errors.Add($"{t.Id}: no actions");
            if (string.IsNullOrWhiteSpace(t.Description) || string.IsNullOrWhiteSpace(t.Technical)) errors.Add($"{t.Id}: missing explanation");
            if ((t.LabFps ?? t.LabLow) is not null && string.IsNullOrWhiteSpace(t.Lab)) errors.Add($"{t.Id}: lab numbers without a lab description");
            if (t.Evidence == Evidence.PerformanceVerified && t.References.Length == 0) errors.Add($"{t.Id}: verified without references");
            foreach (var a in t.Actions)
            {
                if (a.Type == ActionType.Registry)
                {
                    if (string.IsNullOrEmpty(a.Path) || a.Name is null) errors.Add($"{t.Id}: registry action without path/name");
                    else if (!(a.Path.StartsWith(@"HKLM\") || a.Path.StartsWith(@"HKCU\"))) errors.Add($"{t.Id}: only HKLM and HKCU are allowed");
                    if (!Kinds.Contains(a.Kind)) errors.Add($"{t.Id}: bad kind '{a.Kind}'");
                    if (a.Kind != "Delete" && a.Value is null) errors.Add($"{t.Id}: registry action without value");
                    if (a.Path is not null && a.Path.StartsWith(@"HKCU\") && t.RequiresAdmin && t.Actions.All(x => x.Path?.StartsWith(@"HKCU\") == true))
                        errors.Add($"{t.Id}: HKCU-only tweak should not require admin");
                }
                else if (a.Type != ActionType.Service)
                {
                    if (string.IsNullOrEmpty(a.Key) || a.Value is null) errors.Add($"{t.Id}: {a.Type} action needs key and value");
                    if (a.Type == ActionType.Power && a.Key?.Split('/') is { } k && (k.Length != 3 || !Guid.TryParse(k[0], out _) || !Guid.TryParse(k[1], out _) || k[2] is not ("ac" or "dc")))
                        errors.Add($"{t.Id}: power key must be subgroupGuid/settingGuid/ac|dc");
                    if (a.Type == ActionType.NvidiaDrs && !t.Requires.GpuVendors.Contains("NVIDIA"))
                        errors.Add($"{t.Id}: NVIDIA driver settings must require an NVIDIA GPU");
                }
                else
                {
                    if (string.IsNullOrEmpty(a.Service)) errors.Add($"{t.Id}: service action without service");
                    if (!StartTypes.Contains(a.StartType)) errors.Add($"{t.Id}: bad start type '{a.StartType}'");
                }
            }
        }
        // No repeated functions: two tweaks may touch the same setting only as declared alternatives with different values.
        foreach (var g in tweaks.SelectMany(t => t.Actions.Select(a => (Tweak: t, Action: a))).GroupBy(x => x.Action.Target, StringComparer.OrdinalIgnoreCase))
        {
            var users = g.DistinctBy(x => x.Tweak.Id).ToList();
            for (int i = 0; i < users.Count; i++)
                for (int j = i + 1; j < users.Count; j++)
                {
                    var (a, b) = (users[i], users[j]);
                    bool alternatives = a.Tweak.ConflictsWith.Contains(b.Tweak.Id) || b.Tweak.ConflictsWith.Contains(a.Tweak.Id);
                    if (!alternatives || Wanted(a.Action) == Wanted(b.Action)) errors.Add($"{b.Tweak.Id}: repeats {a.Tweak.Id} ({g.Key})");
                }
        }
        foreach (var t in tweaks)
            foreach (var d in t.DependsOn.Concat(t.ConflictsWith))
                if (!ids.Contains(d)) errors.Add($"{t.Id}: references unknown tweak '{d}'");
        return errors;
    }
}
