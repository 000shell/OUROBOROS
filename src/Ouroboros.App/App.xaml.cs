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
        Dialog.Info("Unexpected error", $"{e.Exception.Message}\n\nThe details were written to the log in %LocalAppData%\\OUROBOROS\\logs. No change was left half-applied: interrupted changes are recorded in the journal.");
        e.Handled = true;
    }
}
