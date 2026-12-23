using Forms = System.Windows.Forms;

namespace Ouroboros.App.Infrastructure;

/// <summary>The optional icon next to the clock. It does nothing by itself: no timers and no scans.</summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripItem _restart;

    public Forms.ContextMenuStrip Menu { get; } = new() { ShowImageMargin = false, Renderer = new Forms.ToolStripProfessionalRenderer(new Dark()), ForeColor = System.Drawing.Color.White };

    public Tray(MainWindow window)
    {
        Menu.Items.Add(L.S("Open OUROBOROS", "Abrir OUROBOROS"), null, (_, _) => window.Reopen());
        Menu.Items.Add(L.S("Clean files", "Limpar arquivos"), null, (_, _) => window.Reopen("Cleanup"));
        _restart = Menu.Items.Add("", null, (_, _) => { window.Reopen(); Changes.RestartWindows(); });
        Menu.Items.Add(new Forms.ToolStripSeparator());
        Menu.Items.Add(L.S("Exit", "Sair"), null, (_, _) => window.Quit());
        foreach (Forms.ToolStripItem i in Menu.Items) i.ForeColor = System.Drawing.Color.White;
        Menu.Opening += (_, _) => Refresh();
        Refresh();
        _icon = new Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "OUROBOROS", ContextMenuStrip = Menu, Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) window.Reopen(); };
    }

    private void Refresh()
    {
        int n = Restarts.Count;
        _restart.Enabled = n > 0;
        _restart.Text = n == 0 ? L.S("No restart needed", "Nenhum reinício pendente") : n == 1 ? L.S("Restart to complete 1 change", "Reiniciar para concluir 1 alteração")
            : L.S($"Restart to complete {n} changes", $"Reiniciar para concluir {n} alterações");
    }

    public void Dispose()
    {
        _icon.Visible = false;   // or the icon stays there until the pointer passes over it
        _icon.Dispose();
        Menu.Dispose();
    }

    private sealed class Dark : Forms.ProfessionalColorTable
    {
        private static readonly System.Drawing.Color Back = System.Drawing.Color.FromArgb(0x26, 0x26, 0x26), Over = System.Drawing.Color.FromArgb(0x3D, 0x3D, 0x3D);
        public override System.Drawing.Color ToolStripDropDownBackground => Back;
        public override System.Drawing.Color MenuBorder => Over;
        public override System.Drawing.Color MenuItemBorder => Over;
        public override System.Drawing.Color MenuItemSelected => Over;
        public override System.Drawing.Color SeparatorDark => Over;
        public override System.Drawing.Color SeparatorLight => Over;
    }
}
