using System.IO;
using System.Windows;
using System.Windows.Controls;
using Ouroboros.App.Infrastructure;
using Ouroboros.Core.Detection;
using Ouroboros.Core.Hardware;
using Ouroboros.Core.Network;

namespace Ouroboros.App.Pages;

/// <summary>Home page: what usually holds a PC back and is not a Windows setting. It only warns.</summary>
public sealed class PcCheckPanel : Border
{
    private readonly StackPanel _rows = new();
    private readonly Action<string> _navigate;

    public PcCheckPanel(Action<string> navigate)
    {
        _navigate = navigate;
        Style = Ui.St("Panel");
        Padding = new Thickness(20, 13, 16, 13);
        Margin = new Thickness(0, 10, 0, 0);
        Child = _rows;
        _rows.Children.Add(new TextBlock { Text = L.S("PC check", "Verificação do computador"), FontSize = 15.5, FontWeight = FontWeights.SemiBold });
        _ = FillAsync();
    }

    private async Task FillAsync()
    {
        List<PcWarning> found;
        try { found = await Task.Run(Look); }
        catch (Exception e) { AppState.Log("pc check: " + e.Message); Visibility = Visibility.Collapsed; return; }
        if (found.Count == 0) _rows.Children.Add(Muted(L.S("No problem found in the monitor, memory, network cable and disk.", "Nenhum problema no monitor, na memória, no cabo de rede e no disco.")));
        foreach (var w in found) Row(w);
    }

    private static List<PcWarning> Look()
    {
        var net = ActiveAdapter.Find();
        var c = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
        return PcCheck.Evaluate(GeneratedTweaks.Outputs().Select(o => (o.CurrentHz, o.MaxHz)), AppState.Hardware.MemorySticks,
            net is { Wifi: false } ? (net.LinkMbps, net.MaxMbps) : null, (c.Name.TrimEnd('\\'), c.AvailableFreeSpace / 1073741824.0, c.TotalSize / 1073741824.0));
    }

    private void Row(PcWarning w)
    {
        var (page, title, text) = w.Kind switch
        {
            PcFinding.SlowRefresh => ("Display", L.S($"Monitor at {w.Now} Hz, but it supports {w.Max} Hz", $"Monitor em {w.Now} Hz, mas aceita {w.Max} Hz"), L.S("Movement looks smoother at the higher rate.", "O movimento fica mais fluido na taxa maior.")),
            PcFinding.OneMemoryStick => ("Hardware", L.S("Only one memory stick", "Apenas um pente de memória"), L.S("Two matching sticks usually perform better in games.", "Dois pentes iguais costumam render mais em jogos.")),
            PcFinding.SlowCable => ("Network", L.S($"Network cable at {NetworkPanel.Speed(w.Now)}, but the card supports {NetworkPanel.Speed(w.Max)}", $"Cabo de rede em {NetworkPanel.Speed(w.Now)}, mas a placa aceita {NetworkPanel.Speed(w.Max)}"), L.S("Try a Cat5e cable or better, or another router port.", "Teste um cabo Cat5e ou melhor, ou outra porta do roteador.")),
            _ => ("Cleanup", L.S($"Disk {w.Name} almost full: {w.Now:0} GB free", $"Disco {w.Name} quase cheio: {w.Now:0} GB livres"), L.S("Windows and games need free space to work well.", "O Windows e os jogos precisam de espaço livre para funcionar bem.")),
        };
        var line = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        var open = Ui.Button(L.S("View", "Ver"), () => _navigate(page), "Ghost");
        System.Windows.Automation.AutomationProperties.SetName(open, $"{L.S("View", "Ver")}: {L.T(page)}");
        DockPanel.SetDock(open, Dock.Right);
        line.Children.Add(open);
        line.Children.Add(new TextBlock { Text = Ui.Glyph(page), FontFamily = Ui.IconFont, FontSize = 17, Foreground = Ui.Br("Muted"), Width = 32, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { new TextBlock { Text = title, FontSize = 13.5, FontWeight = FontWeights.SemiBold }, Muted(text) }
        });
        _rows.Children.Add(line);
    }

    private static TextBlock Muted(string text) => new() { Text = text, Style = Ui.St("MutedText"), FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) };
}
