using System.Windows;
using System.Windows.Threading;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Platform;

namespace Ouroboros.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        SmoothScroll.Register();
        Anim.RegisterButtonPress();
        var saved = AppSettings.Early();
        L.Init(saved?.Language);
        L.Register(Resources);
        var lang = Array.IndexOf(e.Args, "--lang");
        if (lang >= 0 && lang + 1 < e.Args.Length) L.Pt = e.Args[lang + 1] == "pt";
        if (!Elevation.IsSupportedPlatform)
        {
            Dialog.Info("Unsupported", "OUROBOROS supports 64-bit (x64) Windows 10 and Windows 11 only. This system is not supported, so nothing will be changed.");
            Shutdown();
            return;
        }
        if (e.Args.Contains("--quit")) { Signal(QuitName); Shutdown(); return; }
        if (e.Args.Length > 0 && Cli.Commands.Contains(e.Args[0]))
        {
            var code = Cli.Run(e.Args);
            Shutdown(code);
            return;
        }
        // One window at a time: two would show different lists of what is applied.
        if (!e.Args.Contains("--capture"))
        {
            _single = new System.Threading.Mutex(true, @"Local\OUROBOROS-window", out var first);
            if (!first) { if (!Signal(ShowName)) ShowRunningWindow(); Shutdown(); return; }
            Listen(ShowName, w => w.Reopen());
            Listen(QuitName, w => w.Quit());
        }
        MainWindow = new MainWindow(e.Args.Contains("--capture") ? null : saved?.Window);
        MainWindow.Show();
    }

    // ---------- a second start, or the uninstaller, talks to the running program (its window can be hidden) ----------

    private const string ShowName = @"Local\OUROBOROS-show", QuitName = @"Local\OUROBOROS-quit";
    private static readonly List<System.Threading.EventWaitHandle> Signals = [];

    private void Listen(string name, Action<MainWindow> act)
    {
        var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, name);
        Signals.Add(signal);
        System.Threading.ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => Dispatcher.BeginInvoke(() => { if (MainWindow is MainWindow w) act(w); }), null, -1, false);
    }

    private static bool Signal(string name)
    {
        if (!System.Threading.EventWaitHandle.TryOpenExisting(name, out var signal)) return false;
        using (signal) return signal.Set();
    }

    /// <summary>Signing out or a setup that needs the files: really close, even with the icon next to the clock.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        if (!e.Cancel) (MainWindow as MainWindow)?.Quit();
    }

    private System.Threading.Mutex? _single;
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);

    private static void ShowRunningWindow()
    {
        using var me = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var p in System.Diagnostics.Process.GetProcessesByName(me.ProcessName))
            using (p)
                if (p.Id != me.Id && p.SessionId == me.SessionId && p.MainWindowHandle != IntPtr.Zero)
                {
                    if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9 /*SW_RESTORE*/);
                    SetForegroundWindow(p.MainWindowHandle);
                    return;
                }
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppState.Log("unhandled: " + e.Exception);
        var args = Environment.GetCommandLineArgs();
        var cap = Array.IndexOf(args, "--capture");
        if (cap > 0 && cap + 1 < args.Length)
        {
            // Capture runs off-screen: a dialog would wait forever, so record the error and stop.
            System.IO.Directory.CreateDirectory(args[cap + 1]);
            System.IO.File.WriteAllText(System.IO.Path.Combine(args[cap + 1], "_error.txt"), e.Exception.ToString());
            e.Handled = true;
            Shutdown(1);
            return;
        }
        Dialog.Info("Unexpected error", $"{e.Exception.Message}\n\nThe details were written to the log in %LocalAppData%\\OUROBOROS\\logs. No change was left half-applied: interrupted changes are recorded in the journal.");
        e.Handled = true;
    }
}
