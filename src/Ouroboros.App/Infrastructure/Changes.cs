using System.Diagnostics;
using System.ServiceProcess;
using System.Text;
using System.Windows;
using Ouroboros.Core.Engine;
using Ouroboros.Core.Platform;
using Ouroboros.Core.Tweaks;

namespace Ouroboros.App.Infrastructure;

/// <summary>
/// The one path every system change in the UI goes through: preview, warnings, elevation, safety net
/// (restore point + snapshot), then the engine. No page applies changes on its own.
/// </summary>
public static class Changes
{
    public static event Action? Changed;
    /// <summary>A change that needs a restart was just made.</summary>
    public static event Action? RestartNeeded;
    /// <summary>The user applied something: what to say, and how to take it back.</summary>
    public static event Action<string, Action>? Applied;
    public static void NotifyChanged()
    {
        AppState.DetectionStale = true;
        if (Restarts.Update()) RestartNeeded?.Invoke();
        Changed?.Invoke();
    }

    public static void RestartElevated(string args = "")
    {
        try
        {
            Process.Start(new ProcessStartInfo(Environment.ProcessPath!, args) { UseShellExecute = true, Verb = "runas" });
            Application.Current.Shutdown();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // User pressed "No" on the UAC prompt: stay as we are.
        }
    }

    public static bool EnsureAdmin(bool needed)
    {
        if (!needed || Elevation.IsElevated) return true;
        if (Dialog.Confirm("Administrator rights needed",
                "This change writes machine-wide settings, which needs administrator rights. OUROBOROS runs without them by default.\n\nRestart OUROBOROS as administrator? Nothing has been changed yet.",
                "Restart as administrator"))
            RestartElevated();
        return false;
    }

    public static IEnumerable<string> AllServiceNames()
    {
        foreach (var s in ServiceController.GetServices()) using (s) yield return s.ServiceName;
    }

    /// <summary>Runs slow work off the UI thread and waits for it with the window alive (a restore point can take a minute).</summary>
    public static T Busy<T>(Func<T> work)
    {
        var win = Application.Current.MainWindow;
        System.ComponentModel.CancelEventHandler stay = (_, e) => e.Cancel = true;
        var task = Task.Run(work);
        var frame = new System.Windows.Threading.DispatcherFrame();
        task.ContinueWith(_ => frame.Continue = false);
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        if (win is not null) { win.IsEnabled = false; win.Closing += stay; }
        try { System.Windows.Threading.Dispatcher.PushFrame(frame); }
        finally
        {
            System.Windows.Input.Mouse.OverrideCursor = null;
            if (win is not null) { win.IsEnabled = true; win.Closing -= stay; }
        }
        return task.GetAwaiter().GetResult();
    }

    /// <summary>Restore point and snapshot once per session, before the first change (spec 0.5 / 20).</summary>
    private static bool SafetyNet()
    {
        if (AppState.SafetyNetDone) return true;
        var s = AppState.Settings;
        if (s.RestorePointBeforeChanges && Elevation.IsElevated)
        {
            var (ok, msg) = Busy(() => RestorePoint.Create($"OUROBOROS {AppState.Version} before changes"));
            AppState.Store.AppendHistory(ok ? "restore-point" : "restore-point-failed", "System Restore", msg);
            if (!ok && !Dialog.Confirm("Restore point not created", msg + "\n\nOUROBOROS still stores the original value of every setting it changes, so each change can be undone from the Restore Center. Continue without a new restore point?", "Continue"))
                return false;
        }
        if (s.SnapshotBeforeChanges)
            AppState.Snapshots.Capture($"Automatic snapshot {DateTime.Now:yyyy-MM-dd HH:mm}", AppState.Database, AllServiceNames());
        AppState.SafetyNetDone = true;
        return true;
    }

    public static bool Apply(IReadOnlyCollection<string> ids)
    {
        var engine = AppState.Engine;
        var plan = engine.Plan(ids);
        if (plan.Blocked.Count > 0)
        {
            var sb = new StringBuilder();
            foreach (var (t, why) in plan.Blocked) sb.AppendLine($"• {t.Name}\n   {why}\n");
            if (plan.Ordered.Count == 0) { Dialog.Info("Nothing can be applied", sb.ToString()); return false; }
            if (!Dialog.Confirm("Some changes are blocked", sb + "\nApply the remaining changes?", "Apply the rest")) return false;
        }
        if (plan.Ordered.Count == 0) return false;

        if (!Accepted(plan.Ordered)) return false;

        if (plan.Ordered.Count > 1 || plan.Ordered.Count != ids.Count)
        {
            var preview = string.Join("\n", plan.Ordered.Select(t =>
                $"• {L.T(t.Name)}{(ids.Contains(t.Id, StringComparer.OrdinalIgnoreCase) ? "" : "   " + L.S("(also needed)", "(também necessário)"))}{(t.RequiresRestart ? "   " + L.S("[restart]", "[reiniciar]") : "")}"));
            if (!Dialog.Confirm("Preview", $"These changes will be applied, in this order:\n\n{preview}", "Apply")) return false;
        }

        if (!EnsureAdmin(plan.Ordered.Any(t => t.RequiresAdmin))) return false;
        if (!SafetyNet()) return false;

        var errors = new List<string>();
        var done = new List<TweakDefinition>();
        foreach (var t in plan.Ordered)
        {
            try { engine.Apply(t.Id); done.Add(t); AppState.Log($"applied {t.Id}"); }
            catch (Exception e) { errors.Add(e.Message); AppState.Log($"apply failed {t.Id}: {e.Message}"); break; } // later items may depend on this one
        }
        NotifyChanged();
        if (done.Count > 0)
            Applied?.Invoke(done.Count == 1 ? L.S("Applied: ", "Aplicado: ") + L.T(done[0].Name) : L.S($"{done.Count} changes applied", $"{done.Count} alterações aplicadas"), () => Restore(done.Select(t => t.Id).ToList()));
        if (errors.Count > 0) Dialog.Info("A change failed", string.Join("\n\n", errors));
        return errors.Count == 0;
    }

    /// <summary>Warnings the user has to accept: security and anti-cheat.</summary>
    private static bool Accepted(IEnumerable<TweakDefinition> tweaks)
    {
        foreach (var t in tweaks)
        {
            if (t.IsSecurity && !Dialog.Confirm($"Security warning: {t.Name}", t.Technical + "\n\nDrawbacks: " + t.Drawbacks, "I understand, apply", danger: true, warning: t.SecurityWarning)) return false;
            if (t.AntiCheatNote is not null && !Dialog.Confirm($"Anti-cheat notice: {t.Name}", t.AntiCheatNote, "Apply anyway")) return false;
        }
        return true;
    }

    /// <summary>Undoes the tweaks that stand in the way of this one and applies it. If that fails, they are put back.</summary>
    public static bool Switch(string id)
    {
        var engine = AppState.Engine;
        var t = engine.Get(id);
        var others = engine.AppliedConflicts(id);
        if (!Accepted([t]) || !EnsureAdmin(t.RequiresAdmin || others.Any(o => o.RequiresAdmin)) || !SafetyNet()) return false;
        var errors = engine.RestoreAll(others.Select(o => o.Id));
        if (errors.Count == 0)
        {
            try { engine.Apply(id); AppState.Log($"switched to {id}"); }
            catch (Exception e)
            {
                errors.Add(e.Message);
                AppState.Log($"switch failed {id}: {e.Message}");
                foreach (var o in others)
                    try { engine.Apply(o.Id); } catch (Exception back) { errors.Add(back.Message); }
            }
        }
        NotifyChanged();
        if (errors.Count > 0) Dialog.Info("A change failed", string.Join("\n\n", errors));
        else Applied?.Invoke(L.S("Applied: ", "Aplicado: ") + L.T(t.Name), () => { if (Restore([id])) Apply(others.Select(o => o.Id).ToList()); });
        return errors.Count == 0;
    }

    /// <summary>Restarts Windows after the user confirms.</summary>
    public static void RestartWindows()
    {
        if (!Dialog.Confirm(L.S("Restart now?", "Reiniciar agora?"), L.S("Save your work first. Open programs will be closed.", "Salve o seu trabalho antes. Os programas abertos serão fechados."), L.S("Restart", "Reiniciar"))) return;
        Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { UseShellExecute = false, CreateNoWindow = true });
    }

    /// <summary>Adds the settings a newer version brought to a tweak that is already applied.</summary>
    public static bool Update(string id)
    {
        var engine = AppState.Engine;
        var t = engine.Get(id);
        if (!Dialog.Confirm(L.S($"Update: {t.Name}", $"Atualizar: {L.T(t.Name)}"), L.T(t.Summary) + "\n\n" + L.S("Possible disadvantages: ", "Possíveis desvantagens: ") + L.T(t.Drawbacks), L.S("Update", "Atualizar"))) return false;
        if (!EnsureAdmin(t.RequiresAdmin) || !SafetyNet()) return false;
        var ok = true;
        try { engine.Update(id); AppState.Log($"updated {id}"); }
        catch (Exception e) { ok = false; AppState.Log($"update failed {id}: {e.Message}"); Dialog.Info("A change failed", e.Message); }
        NotifyChanged();
        return ok;
    }

    /// <summary>For a setting Windows already had before OUROBOROS: goes to the value of a clean Windows.</summary>
    public static void UseWindowsDefault(string id)
    {
        if (!EnsureAdmin(AppState.Engine.TryGet(id)?.RequiresAdmin ?? true) || !SafetyNet()) return;
        try { AppState.Engine.UseWindowsDefault(id); Restarts.WasInPlace(id); AppState.Log($"windows default {id}"); }
        catch (Exception e) { AppState.Log($"windows default failed {id}: {e.Message}"); Dialog.Info("A change failed", e.Message); }
        NotifyChanged();
    }

    public static bool Restore(IReadOnlyCollection<string> ids)
    {
        var engine = AppState.Engine;
        var defs = ids.Select(engine.TryGet).OfType<TweakDefinition>().ToList();
        if (!EnsureAdmin(defs.Any(t => t.RequiresAdmin))) return false;
        var errors = engine.RestoreAll(ids);
        foreach (var id in ids) AppState.Log($"restore {id}");
        NotifyChanged();
        if (errors.Count > 0) { Dialog.Info("Restore problems", string.Join("\n\n", errors)); return false; }
        return true;
    }
}
