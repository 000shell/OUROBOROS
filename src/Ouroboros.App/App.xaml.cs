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
        L.Init(AppSettings.EarlyLanguage());
        L.Register(Resources);
        var lang = Array.IndexOf(e.Args, "--lang");
        if (lang >= 0 && lang + 1 < e.Args.Length) L.Pt = e.Args[lang + 1] == "pt";
        if (!Elevation.IsSupportedPlatform)
        {
            Dialog.Info("Unsupported", "OUROBOROS supports 64-bit (x64) Windows 10 and Windows 11 only. This system is not supported, so nothing will be changed.");
            Shutdown();
            return;
        }
        if (e.Args.Length > 0 && Cli.Commands.Contains(e.Args[0]))
        {
            var code = Cli.Run(e.Args);
            Shutdown(code);
            return;
        }
        MainWindow = new MainWindow();
        MainWindow.Show();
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
