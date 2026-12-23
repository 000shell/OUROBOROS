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

    /// <summary>
    /// Each person's changes are kept apart, so an undo never writes one person's values into another account. The
    /// folder stays inside the administrator's profile: a standard account must not be able to edit what gets restored.
    /// </summary>
    public static string DefaultRoot => RootFor(Platform.SignedInUser.Sid);

    internal static string RootFor(string? sid)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OUROBOROS");
        return sid is null ? root : Path.Combine(root, "users", sid);
    }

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
        // A damaged file (disk full, power loss) must not stop the app: use the previous copy, and set the damaged one aside.
        foreach (var path in new[] { StatePath, StatePath + ".bak" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                var list = JsonSerializer.Deserialize<List<AppliedTweak>>(File.ReadAllText(path), TweakJson.Options) ?? throw new JsonException("empty");
                var applied = new Dictionary<string, AppliedTweak>(StringComparer.OrdinalIgnoreCase);
                foreach (var a in list) applied[a.Id] = a;
                return applied;
            }
            catch (JsonException) { SetAside(path); }
        }
        return new(StringComparer.OrdinalIgnoreCase);
    }

    private void SetAside(string path)
    {
        var kept = $"{path}.damaged-{DateTime.UtcNow:yyyyMMddHHmmss}";
        File.Move(path, kept, overwrite: true);
        AppendHistory("damaged-file", Path.GetFileName(path), $"Kept as {Path.GetFileName(kept)}");
    }

    public void SaveApplied(Dictionary<string, AppliedTweak> applied)
    {
        if (File.Exists(StatePath)) File.Copy(StatePath, StatePath + ".bak", overwrite: true);
        WriteAtomic(StatePath, JsonSerializer.Serialize(applied.Values.OrderBy(a => a.AppliedAtUtc).ToList(), TweakJson.Options));
    }

    /// <summary>Written before a change starts, deleted when it finishes. Survives crashes and power loss.</summary>
    public void WriteJournal(PendingJournal j) => WriteAtomic(JournalPath, JsonSerializer.Serialize(j, TweakJson.Options));
    public PendingJournal? ReadJournal()
    {
        if (!File.Exists(JournalPath)) return null;
        try { return JsonSerializer.Deserialize<PendingJournal>(File.ReadAllText(JournalPath), TweakJson.Options); }
        catch (JsonException) { SetAside(JournalPath); return null; }
    }
    public void ClearJournal() { if (File.Exists(JournalPath)) File.Delete(JournalPath); }

    public void AppendHistory(string action, string subject, string detail = "")
    {
        var line = JsonSerializer.Serialize(new HistoryEntry(DateTime.UtcNow, action, subject, detail));
        // The history is information only: a full disk or a busy file must not turn a finished change into an error.
        try { File.AppendAllText(HistoryPath, line + Environment.NewLine); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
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
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            fs.Write(System.Text.Encoding.UTF8.GetBytes(content));
            fs.Flush(flushToDisk: true); // on disk before the rename, so power loss cannot leave an empty file
        }
        // An antivirus or backup program can hold the old file for a moment: try again for about a second.
        for (int attempt = 1; ; attempt++)
        {
            try { File.Move(tmp, path, overwrite: true); return; }
            catch (Exception e) when (attempt < 10 && e is (IOException or UnauthorizedAccessException)) { Thread.Sleep(20 * attempt); }
        }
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
