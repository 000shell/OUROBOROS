using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Engine;

namespace Ouroboros.App.Pages;

/// <summary>Save the applied tweaks to a file and repeat them later, with a preview of what would change.</summary>
public sealed class ProfilesPage : UserControl
{
    private const string Filter = "OUROBOROS (*.ouroboros.json)|*.ouroboros.json|JSON (*.json)|*.json";
    private readonly StackPanel _preview = new();

    public ProfilesPage()
    {
        var (root, body, toolbar) = Ui.Page("Profiles", L.S("Repeat your choices on another PC or after reinstalling Windows.", "Repita suas escolhas em outro PC ou depois de formatar."));
        toolbar.Children.Add(Ui.Button(L.S("Save my changes to a file", "Salvar minhas alterações em um arquivo"), Save, "Primary"));
        var open = Ui.Button(L.S("Open a profile", "Abrir um perfil"), Open);
        open.Margin = new Thickness(8, 0, 0, 0);
        toolbar.Children.Add(open);
        body.Children.Add(Ui.Muted(L.S("The file lists which tweaks you applied. It has no name, serial number or other personal data. Changes to one device, services and startup programs are left out, because they belong to this PC.",
            "O arquivo lista quais ajustes você aplicou. Não tem nome, número de série nem outro dado pessoal. Mudanças em um dispositivo, serviços e programas de inicialização ficam de fora, porque são deste PC.")));
        body.Children.Add(_preview);
        Content = root;
    }

    private static void Save()
    {
        var p = ProfileService.Create(AppState.Engine, AppState.Database, L.S("My changes", "Minhas alterações"));
        if (p.Tweaks.Count == 0) { Dialog.Info(L.S("Nothing to save", "Nada para salvar"), L.S("You have not applied any tweak yet.", "Você ainda não aplicou nenhum ajuste.")); return; }
        var dlg = new SaveFileDialog { FileName = $"{DateTime.Now:yyyy-MM-dd}.ouroboros.json", Filter = Filter };
        if (dlg.ShowDialog() != true) return;
        try
        {
            ProfileService.Save(p, dlg.FileName);
            Dialog.Info(L.S("Profile saved", "Perfil salvo"), L.S($"{p.Tweaks.Count} tweak(s) saved.", $"{p.Tweaks.Count} ajuste(s) salvo(s)."));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Dialog.Info(L.S("Profile not saved", "Perfil não salvo"), e.Message); }
    }

    private void Open()
    {
        var dlg = new OpenFileDialog { Filter = Filter };
        if (dlg.ShowDialog() == true) Show(dlg.FileName);
    }

    /// <summary>Reads the file and lists what it would do. Nothing changes until Apply is pressed.</summary>
    internal void Show(string path)
    {
        _preview.Children.Clear();
        ProfilePreview p;
        try { p = ProfileService.Preview(ProfileService.Load(path), AppState.Engine, AppState.Database); }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Dialog.Info(L.S("Profile not opened", "Perfil não aberto"), L.T(e.Message));
            return;
        }
        _preview.Children.Add(Ui.H2(Path.GetFileName(path)));
        if (p.ToApply.Count > 0)
        {
            var go = Ui.Button(L.S($"Apply {p.ToApply.Count} tweak(s)", $"Aplicar {p.ToApply.Count} ajuste(s)"), () =>
            {
                Changes.Apply(p.ToApply.Select(t => t.Id).ToList());
                Show(path);
            }, "Primary");
            go.HorizontalAlignment = HorizontalAlignment.Left;
            go.Margin = new Thickness(0, 0, 0, 12);
            _preview.Children.Add(go);
        }
        Section(L.S("Would be applied", "Vão ser aplicados"), p.ToApply.Select(t => L.T(t.Name)));
        Section(L.S("Already in place", "Já estão assim"), p.AlreadyDone.Select(t => L.T(t.Name)));
        Section(L.S("Not for this PC", "Não servem para este PC"), p.NotForThisPc.Select(x => $"{L.T(x.Tweak.Name)} — {L.T(x.Reason)}"));
        Section(L.S("Not in this version of OUROBOROS", "Não existem nesta versão do OUROBOROS"), p.Unknown);
    }

    private void Section(string title, IEnumerable<string> lines)
    {
        var list = lines.ToList();
        if (list.Count == 0) return;
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = $"{title} ({list.Count})", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        foreach (var l in list) sp.Children.Add(Ui.Muted("• " + l));
        _preview.Children.Add(Ui.Panel(sp));
    }
}
