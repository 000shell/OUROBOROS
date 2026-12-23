namespace Ouroboros.App.Infrastructure;

/// <summary>
/// Which changes still wait for a restart. Applying and then undoing one cancels out, so the bar at the top of the window
/// disappears by itself. The list is saved, because closing OUROBOROS does not restart Windows.
/// </summary>
public static class Restarts
{
    private static HashSet<string> _applied = [];

    private static Dictionary<string, DateTime> Waiting => AppState.Settings.WaitingForRestart;
    public static int Count => Waiting.Count;

    public static void Start()
    {
        _applied = AppliedIds();
        var boot = DateTime.UtcNow - TimeSpan.FromMilliseconds(Environment.TickCount64);
        foreach (var (id, when) in Waiting.ToList())
            if (when < boot) Waiting.Remove(id);
    }

    /// <summary>Compares what is applied now with the last look. Returns true when a change was added to the list.</summary>
    public static bool Update()
    {
        var now = AppliedIds();
        var changed = now.Except(_applied).Concat(_applied.Except(now)).ToList();
        _applied = now;
        var added = false;
        foreach (var id in changed)
        {
            if (AppState.Engine.TryGet(id) is not { RequiresRestart: true }) continue;
            if (Waiting.Remove(id)) continue;
            Waiting[id] = DateTime.UtcNow;
            added = true;
        }
        if (changed.Count > 0) AppState.SaveSettings();
        return added;
    }

    /// <summary>A setting that was in place without OUROBOROS is about to change, so the next look must see the difference.</summary>
    public static void WasInPlace(string id) => _applied.Add(id);

    private static HashSet<string> AppliedIds() => AppState.Engine.Undoable.Select(a => a.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
