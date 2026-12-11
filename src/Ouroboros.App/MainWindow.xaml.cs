using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Ouroboros.App.Infrastructure;
using Ouroboros.App.Pages;
using Ouroboros.Core.Platform;

namespace Ouroboros.App;

public partial class MainWindow : Window
{
    private sealed record NavEntry(string Title, Func<UIElement> Create, bool Header = false);

    private readonly List<NavEntry> _entries;

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = $"v{AppState.Version}";
        _entries =
        [
            new("Dashboard", () => new DashboardPage(Navigate)),
            new("Hardware", () => new HardwarePage()),
            new("OPTIMIZE", null!, true),
            new("Windows", () => new TweakListPage("Windows", "Debloat, consumer features, Copilot and other optional Windows behavior.", ["Windows"])),
            new("Privacy", () => new TweakListPage("Privacy", "Telemetry and personalization. These settings change what data leaves the PC; they are not performance tweaks.", ["Privacy"])),
            new("Security & Updates", () => new TweakListPage("Security & Updates", "Windows Update, Microsoft Defender and Windows Firewall. Each control is separate and never part of a preset.", ["Security & Updates"])),
            new("CPU & Power", () => new TweakListPage("CPU & Power", "Scheduler, power throttling and background services that affect CPU time.", ["CPU & Power"])),
            new("Gaming", () => new TweakListPage("Gaming", "Windows features that run alongside games.", ["Gaming"])),
            new("GPU", () => new TweakListPage("GPU", "Graphics scheduling and NVIDIA driver settings (global profile).", ["GPU"], Notes.Gpu)),
            new("Mouse & Keyboard", () => new TweakListPage("Mouse & Keyboard", "Pointer, repeat and accessibility shortcuts. Changes apply immediately, no sign-out needed.", ["Mouse & Keyboard"], Notes.Input)),
            new("USB & HID", () => new TweakListPage("USB & HID", "USB power management on the active power plan.", ["USB & HID"], Notes.Usb)),
            new("Network", () => new TweakListPage("Network", "Power-saving properties of your network adapters, and Wi-Fi/Bluetooth radios.", ["Network"], Notes.Network)),
            new("Display", () => new TweakListPage("Display", "Refresh rate of each connected display.", ["Display"], Notes.Display)),
            new("Services", () => new ServicesPage()),
            new("Startup", () => new StartupPage()),
            new("Cleanup", () => new CleanupPage()),
            new("MANAGE", null!, true),
            new("Tweak Database", () => new TweakListPage("Tweak Database", "Every optimization OUROBOROS knows, with its evidence and compatibility on this PC.", null)),
            new("Restore Center", () => new RestorePage()),
            new("Settings", () => new SettingsPage()),
            new("Documentation", () => new DocsPage()),
        ];
        foreach (var e in _entries)
        {
            if (e.Header)
                Nav.Items.Add(new ListBoxItem
                {
                    Content = new TextBlock { Text = e.Title, Style = (Style)FindResource("Label") },
                    IsEnabled = false, Margin = new Thickness(12, 14, 0, 4), Focusable = false
                });
            else
                Nav.Items.Add(new ListBoxItem { Content = e.Title, Tag = e, Style = (Style)FindResource("NavItem"), FontSize = 13.5 });
        }
        ElevationText.Text = Elevation.IsElevated ? "Running as administrator" : "Running without administrator rights";
        Changes.Changed += RefreshAlerts;
        SourceInitialized += (_, _) => UseDarkTitleBar();
        Loaded += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        try { await Task.Run(AppState.Initialize); }
        catch (Exception e)
        {
            AppState.Log("init failed: " + e);
            Dialog.Info("OUROBOROS could not start", e.Message);
            Close();
            return;
        }
        Loading.Visibility = Visibility.Collapsed;
        var args = Environment.GetCommandLineArgs();
        var cap = Array.IndexOf(args, "--capture");
        if (cap > 0 && cap + 1 < args.Length) { await CaptureAsync(args[cap + 1]); return; }
        CheckJournal();
        RefreshAlerts();
        Nav.SelectedIndex = 0;
    }

    /// <summary>Developer option: renders every page to PNG (README screenshots, visual checks). Read-only.</summary>
    private async Task CaptureAsync(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        RefreshAlerts();
        foreach (ListBoxItem item in Nav.Items)
        {
            if (item.Tag is not NavEntry e) continue;
            Nav.SelectedItem = item;
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            await Task.Delay(400);
            var content = (FrameworkElement)Content;
            var dpi = VisualTreeHelper.GetDpi(this);
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(
                (int)(content.ActualWidth * dpi.DpiScaleX), (int)(content.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            bmp.Render(content);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using var fs = System.IO.File.Create(System.IO.Path.Combine(dir, $"{e.Title.Replace(" ", "").Replace("&", "and")}.png"));
            enc.Save(fs);
        }
        Close();
    }

    /// <summary>Spec 0.11: an unfinished journal means a change was interrupted. Tell the user and offer to undo it.</summary>
    private void CheckJournal()
    {
        var j = AppState.Engine.PendingJournal;
        if (j is null) return;
        var restore = Dialog.Confirm("An earlier change was interrupted",
            $"OUROBOROS was stopped while it was running \"{j.Operation}\" for {j.Subject} (started {j.StartedUtc.ToLocalTime():g}), for example by a crash or power loss.\n\n" +
            "Restore the original values that were recorded before that change?", "Restore originals");
        if (!restore) return;
        if (!Changes.EnsureAdmin(true)) return;
        Dialog.Info("Recovery", AppState.Engine.RecoverJournal() ?? "Nothing to recover.");
    }

    public void Navigate(string title)
    {
        foreach (ListBoxItem item in Nav.Items)
            if (item.Tag is NavEntry e && e.Title == title) { Nav.SelectedItem = item; return; }
    }

    private void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedItem is ListBoxItem { Tag: NavEntry entry })
        {
            try { Host.Content = entry.Create(); }
            catch (Exception ex)
            {
                AppState.Log($"page {entry.Title} failed: {ex}");
                Host.Content = new TextBlock { Text = $"This page could not be loaded: {ex.Message}", Margin = new Thickness(28) };
            }
        }
    }

    private void RefreshAlerts()
    {
        Alerts.Children.Clear();
        if (AppState.Engine is null) return;
        if (!Elevation.IsSupportedPlatform)
            Alerts.Children.Add(Ui.Alert("Unsupported system: OUROBOROS supports 64-bit (x64) Windows 10 and 11 only. No changes will be made.", "Danger"));
        var reverted = AppState.Engine.FindReverted();
        if (reverted.Count > 0)
        {
            var names = string.Join(", ", reverted.Select(t => t.Name).Take(4)) + (reverted.Count > 4 ? $" and {reverted.Count - 4} more" : "");
            Alerts.Children.Add(Ui.Alert($"Reverted by Windows — reapply? {names}. Review them in the Restore Center.", "Warning",
                ("Open Restore Center", () => Navigate("Restore Center"))));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private void UseDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int on = 1;
        if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0) DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int)); // pre-20H1 id
    }
}
