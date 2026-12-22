using System.Text.Json;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Engine;

/// <summary>A list of tweak ids to repeat on another PC or after reinstalling Windows. It holds no values and no personal data.</summary>
public sealed class TweakProfile
{
    public const int CurrentFormat = 1;
    public int Format { get; init; }
    public string Name { get; init; } = "";
    public string AppVersion { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public List<string> Tweaks { get; init; } = [];
}

/// <summary>What loading a profile would do on this PC, decided before anything changes.</summary>
public sealed record ProfilePreview(
    List<TweakDefinition> ToApply, List<TweakDefinition> AlreadyDone,
    List<(TweakDefinition Tweak, string Reason)> NotForThisPc, List<string> Unknown);

public static class ProfileService
{
    private const long MaxBytes = 1 << 20;

    /// <summary>
    /// The applied tweaks of the built-in database. Device-specific changes, services and startup programs belong to one
    /// PC and are left out.
    /// </summary>
    public static TweakProfile Create(TweakEngine engine, IEnumerable<TweakDefinition> database, string name) => new()
    {
        Format = TweakProfile.CurrentFormat, Name = name, CreatedUtc = DateTime.UtcNow,
        AppVersion = typeof(ProfileService).Assembly.GetName().Version?.ToString(3) ?? "",
        Tweaks = database.Where(t => !t.Retired && engine.IsApplied(t.Id)).Select(t => t.Id).Order(StringComparer.Ordinal).ToList()
    };

    public static void Save(TweakProfile p, string path) => StateStore.WriteAtomic(path, JsonSerializer.Serialize(p, TweakJson.Options));

    public static TweakProfile Load(string path)
    {
        if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("The file is not an OUROBOROS profile.");
        TweakProfile? p;
        try { p = JsonSerializer.Deserialize<TweakProfile>(File.ReadAllText(path), TweakJson.Options); }
        catch (JsonException) { p = null; }
        if (p is null || p.Format < 1 || p.Tweaks is null) throw new InvalidDataException("The file is not an OUROBOROS profile.");
        if (p.Format > TweakProfile.CurrentFormat) throw new InvalidDataException("This profile was made by a newer version of OUROBOROS.");
        return p;
    }

    /// <summary>The file only chooses among tweaks OUROBOROS already has: it can never bring its own settings.</summary>
    public static ProfilePreview Preview(TweakProfile p, TweakEngine engine, IEnumerable<TweakDefinition> database)
    {
        var known = database.Where(t => !t.Retired).ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        var result = new ProfilePreview([], [], [], []);
        foreach (var id in p.Tweaks.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!known.TryGetValue(id, out var t)) { result.Unknown.Add(id); continue; }
            if (engine.IsApplied(id) || engine.IsInTargetState(id)) { result.AlreadyDone.Add(t); continue; }
            var ev = engine.Evaluate(id);
            // A dependency may be in the same profile; the plan resolves the order later.
            if (TweakEngine.IsApplicable(ev.State) || ev.State == Compatibility.BlockedByDependency) result.ToApply.Add(t);
            else result.NotForThisPc.Add((t, ev.Reason));
        }
        return result;
    }
}
