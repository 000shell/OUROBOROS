using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Apps;
using Ouroboros.Core.Platform;

namespace Ouroboros.App.Pages;

/// <summary>Preinstalled Store apps that can be removed for this user, and the way back for the ones removed here.</summary>
public sealed class AppsPage : UserControl
{
    private readonly StackPanel _body;

    public AppsPage()
    {
        var (root, body, toolbar) = Ui.Page("Apps", L.S("Remove apps that came with Windows and you do not use.", "Remova apps que vieram com o Windows e você não usa."));
        _body = body;
        toolbar.Children.Add(Ui.Button("Refresh", Render));
        Content = root;
        Render();
    }

    private async void Render()
    {
        _body.Children.Clear();
        if (SignedInUser.Name is { } user)
        {
            // Windows removes apps for the account that asks: this would be the administrator, not the person signed in.
            _body.Children.Add(Ui.Muted(L.S($"Windows can only remove apps for the account that runs OUROBOROS. Sign in as an administrator to use this page; you are signed in as {user}.",
                $"O Windows só remove apps da conta que executa o OUROBOROS. Entre com uma conta de administrador para usar esta página; você entrou como {user}.")));
            return;
        }
        List<InstalledApp> apps;
        try { apps = await Task.Run(AppRemover.Installed); }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or TypeLoadException)
        {
            AppState.Log("apps: " + e.Message);
            _body.Children.Add(Ui.Muted(L.S("Windows did not provide the list of apps. The app service may be turned off or missing on this PC.", "O Windows não forneceu a lista de apps. O serviço de apps pode estar desligado ou não existir neste PC.")));
            return;
        }
        _body.Children.Clear();
        _body.Children.Add(Ui.Muted(L.S("Only for your account. Removing one deletes what the app saved on this PC. You can install it again later, here or from the Microsoft Store. It frees space, but does not raise FPS.",
            "Só na sua conta. Remover apaga o que o app salvou neste PC. Você pode instalar de novo depois, aqui ou pela Microsoft Store. Libera espaço, mas não aumenta o FPS.")));
        if (apps.Count == 0)
            _body.Children.Add(new TextBlock { Text = L.S("None of the apps OUROBOROS can remove is installed here.", "Nenhum dos apps que o OUROBOROS pode remover está instalado aqui."), Margin = new Thickness(0, 14, 0, 0), FontWeight = FontWeights.SemiBold });
        foreach (var a in apps) _body.Children.Add(Row(a.Known.Name, a.Known.About, a.Known.Note, L.S("Remove", "Remover"), () => Remove(a)));

        var missing = AppRemover.Missing(AppState.Store, apps);
        if (missing.Count == 0) return;
        _body.Children.Add(Ui.H2(L.S("Removed by OUROBOROS", "Removidos pelo OUROBOROS")));
        foreach (var r in missing) _body.Children.Add(Row(r.Name, r.RemovedUtc.ToLocalTime().ToString("g", L.Culture), "", L.S("Install again", "Instalar de novo"), () => Reinstall(r)));
    }

    private static UIElement Row(string name, string about, string note, string action, Action click)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = name, FontWeight = FontWeights.SemiBold });
        left.Children.Add(Ui.Muted(about));
        if (note.Length > 0) { var b = Ui.Badge(note, "Warning", null, "E7BA"); b.Margin = new Thickness(0, 6, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Left; left.Children.Add(b); }
        g.Children.Add(left);
        var btn = Ui.Button(action, click);
        btn.VerticalAlignment = VerticalAlignment.Center;
        btn.MinWidth = 120;
        System.Windows.Automation.AutomationProperties.SetName(btn, $"{action} {name}");
        Grid.SetColumn(btn, 1);
        g.Children.Add(btn);
        return new Border { Child = g, BorderBrush = Ui.Br("Line"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 10, 0, 10) };
    }

    private void Remove(InstalledApp a)
    {
        var name = L.T(a.Known.Name);
        var note = a.Known.Note.Length > 0 ? L.T(a.Known.Note) + "\n\n" : "";
        if (!Dialog.Confirm(L.S($"Remove {name}?", $"Remover {name}?"), note + L.S("What the app saved on this PC is deleted and does not come back, even if you install it again.",
                "O que o app salvou neste PC é apagado e não volta, mesmo que você instale de novo."), L.S("Remove", "Remover"), danger: true)) return;
        try { Changes.Busy(() => { AppRemover.Remove(a, AppState.Store).GetAwaiter().GetResult(); return true; }); }
        catch (Exception e) when (e is Core.Engine.TweakException or COMException or UnauthorizedAccessException)
        {
            AppState.Log($"app remove {a.FamilyName}: {e}");
            Dialog.Info(L.S("The app was not removed", "O app não foi removido"), e.Message);
        }
        Render();
    }

    private void Reinstall(RemovedApp r)
    {
        if (!Changes.Busy(() => AppRemover.TryReinstall(r, AppState.Store).GetAwaiter().GetResult()))
        {
            // The files are gone from this PC: only the Store has them.
            try { Process.Start(new ProcessStartInfo(AppRemover.StoreLink(r)) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception)
            {
                Dialog.Info(L.S("Microsoft Store not found", "Microsoft Store não encontrada"), L.S("This app has to be downloaded from the Microsoft Store, which is not installed on this PC.", "Este app precisa ser baixado da Microsoft Store, que não está instalada neste PC."));
            }
        }
        Render();
    }
}
