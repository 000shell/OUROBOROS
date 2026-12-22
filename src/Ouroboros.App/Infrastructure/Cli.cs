using System.IO;
using System.Runtime.InteropServices;
using Ouroboros.Core.Engine;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// Headless commands for the uninstaller and lab automation. Every command uses the same engine, snapshots
/// and journal as the UI. Exit code 0 = success.
/// </summary>
public static class Cli
{
    public static readonly string[] Commands = ["--restore-all", "--apply", "--restore", "--update", "--snapshot", "--verify", "--list-applied", "--recover-journal", "--help"];

    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int pid);

    public static int Run(string[] args)
    {
        AttachConsole(-1); // print into the calling console when there is one
        void Out(string s) { Console.WriteLine(s); AppState.Log("cli: " + s); }
        try
        {
            AppState.Initialize();
            var engine = AppState.Engine;
            switch (args[0])
            {
                case "--help":
                    Out("OUROBOROS " + AppState.Version + "\n  --apply <id>...  --restore <id>...  --update <id>...  --restore-all  --snapshot <name>  --verify  --list-applied  --recover-journal");
                    return 0;
                case "--list-applied":
                    foreach (var a in engine.Applied.Values) Out($"{a.Id}\t{a.AppliedAtUtc:O}");
                    return 0;
                case "--verify":
                    var reverted = engine.FindReverted();
                    foreach (var t in reverted) Out($"REVERTED {t.Id}");
                    Out($"{engine.Applied.Count} applied, {reverted.Count} reverted");
                    return reverted.Count == 0 ? 0 : 3;
                case "--snapshot":
                    var s = AppState.Snapshots.Capture(args.Length > 1 ? args[1] : $"CLI snapshot {DateTime.Now:yyyy-MM-dd HH:mm}", AppState.Database, Changes.AllServiceNames());
                    Out($"snapshot {s.FileName} ({s.Values.Count} values)");
                    return 0;
                case "--recover-journal":
                    Out(engine.RecoverJournal() ?? "no journal");
                    return 0;
                case "--apply":
                {
                    var plan = engine.Plan(args.Skip(1).ToList());
                    foreach (var (t, why) in plan.Blocked) Out($"BLOCKED {t.Id}: {why}");
                    if (plan.Blocked.Count > 0) return 2;
                    foreach (var t in plan.Ordered) { engine.Apply(t.Id); Out($"applied {t.Id}"); }
                    return 0;
                }
                case "--update":
                    if (args.Length < 2) return 2;
                    foreach (var id in args.Skip(1)) { engine.Update(id); Out($"updated {id}"); }
                    return 0;
                case "--restore":
                {
                    var unknown = args.Skip(1).Where(i => !engine.IsApplied(i)).ToList();
                    foreach (var i in unknown) Out($"NOT APPLIED {i}");
                    if (unknown.Count > 0 || args.Length < 2) return 2;
                    var errors = engine.RestoreAll(args.Skip(1).ToList());
                    foreach (var e in errors) Out("ERROR " + e);
                    return errors.Count == 0 ? 0 : 1;
                }
                case "--restore-all":
                {
                    var n = engine.Applied.Count;
                    var errors = engine.RestoreAll();
                    foreach (var e in errors) Out("ERROR " + e);
                    Out($"restored {n - engine.Applied.Count} of {n}");
                    return errors.Count == 0 ? 0 : 1;
                }
            }
            Out("unknown command; use --help");
            return 64;
        }
        catch (Exception e)
        {
            Out("ERROR " + e.Message);
            return 1;
        }
    }
}
