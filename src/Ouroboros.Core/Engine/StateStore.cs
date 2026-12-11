using System.Text.Json;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.Core.Engine;

public sealed record HistoryEntry(DateTime TimeUtc, string Action, string Subject, string Detail);

/// <summary>
/// Persistent state in %LocalAppData%\OUROBOROS (spec 0.2): applied tweaks with their original values,
/// the pending-changes journal (spec 0.11) and an append-only audit history (spec 28).
/// </summary>
public sealed class StateStore
{
    public string Root { get; }
    private string StatePath => Path.Combine(Root, "applied.json");
    private string JournalPath => Path.Combine(Root, "journal", "pending.json");
    private string HistoryPath => Path.Combine(Root, "history.jsonl");
    public string SnapshotDir => Path.Combine(Root, "snapshots");
    public string LogDir => Path.Combine(Root, "logs");

    public static string DefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OUROBOROS");

    public StateStore(string? root = null)
    {
        Root = root ?? DefaultRoot;
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Path.Combine(Root, "journal"));
        Directory.CreateDirectory(SnapshotDir);
        Directory.CreateDirectory(LogDir);
    }

    public Dictionary<string, AppliedTweak> LoadApplied()
    {
        if (!File.Exists(StatePath)) return new(StringComparer.OrdinalIgnoreCase);
        var list = JsonSerializer.Deserialize<List<AppliedTweak>>(File.ReadAllText(StatePath), TweakJson.Options) ?? [];
        return list.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
    }

    public void SaveApplied(Dictionary<string, AppliedTweak> applied) =>
        WriteAtomic(StatePath, JsonSerializer.Serialize(applied.Values.OrderBy(a => a.AppliedAtUtc).ToList(), TweakJson.Options));

    /// <summary>Written before a change starts, deleted when it finishes. Survives crashes and power loss.</summary>
    public void WriteJournal(PendingJournal j) => WriteAtomic(JournalPath, JsonSerializer.Serialize(j, TweakJson.Options));
    public PendingJournal? ReadJournal() =>
        File.Exists(JournalPath) ? JsonSerializer.Deserialize<PendingJournal>(File.ReadAllText(JournalPath), TweakJson.Options) : null;
    public void ClearJournal() { if (File.Exists(JournalPath)) File.Delete(JournalPath); }

    public void AppendHistory(string action, string subject, string detail = "")
    {
        var line = JsonSerializer.Serialize(new HistoryEntry(DateTime.UtcNow, action, subject, detail));
        File.AppendAllText(HistoryPath, line + Environment.NewLine);
    }

    public List<HistoryEntry> ReadHistory()
    {
        if (!File.Exists(HistoryPath)) return [];
        return File.ReadLines(HistoryPath)
            .Select(l => { try { return JsonSerializer.Deserialize<HistoryEntry>(l); } catch { return null; } })
            .OfType<HistoryEntry>().ToList();
    }

    internal static void WriteAtomic(string path, string content)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, content);
        File.Move(tmp, path, overwrite: true);
    }
}

/// <summary>Journal of a change in progress: the originals captured so far, so an interrupted change can be undone.</summary>
public sealed class PendingJournal
{
    public required string Operation { get; init; }  // "apply" / "restore" / "gamemode"
    public required string Subject { get; init; }
    public DateTime StartedUtc { get; init; } = DateTime.UtcNow;
    public List<OriginalValue> Originals { get; init; } = [];
}
