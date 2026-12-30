using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace SoundGamesFX;

// bolinha única: verde = On, vermelha = Off, na janela e na bandeja
partial class MainWindow
{
    readonly Button power = new() { MinWidth = 90 };
    readonly Ellipse dot = new() { Width = 14, Height = 14, Margin = new(0, 0, 8, 0) };
    readonly TextBlock powerText = new();
    readonly Forms.ToolStripMenuItem trayPower = new();
    System.Drawing.Bitmap onDot, offDot;
    System.Drawing.Icon onIcon, offIcon;

    void SetupPower()
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(dot);
        content.Children.Add(powerText);
        power.Content = content;
        power.Click += (_, _) => TogglePower();
    }

    void TogglePower()
    {
        cfg.EqOn = !cfg.EqOn;
        Apply();
        ShowPower();
    }

    void ShowPower()
    {
        dot.Fill = cfg.EqOn ? Brushes.LimeGreen : Brushes.Red;
        powerText.Text = cfg.EqOn ? "On" : "Off";
        if (onDot == null) return;
        trayPower.Image = cfg.EqOn ? onDot : offDot;
        trayPower.Text = powerText.Text;
        tray.Icon = cfg.EqOn ? onIcon : offIcon;
    }

    void SetupTrayPower(System.Drawing.Icon app)
    {
        (onDot, onIcon) = Draw(app, System.Drawing.Color.LimeGreen);
        (offDot, offIcon) = Draw(app, System.Drawing.Color.Red);
        trayPower.Click += (_, _) => TogglePower();
        tray.ContextMenuStrip.Items.Insert(0, trayPower);
        ShowPower();
    }

    static (System.Drawing.Bitmap, System.Drawing.Icon) Draw(System.Drawing.Icon app, System.Drawing.Color color)
    {
        using var brush = new System.Drawing.SolidBrush(color);
        var small = new System.Drawing.Bitmap(16, 16);
        using (var g = System.Drawing.Graphics.FromImage(small)) g.FillEllipse(brush, 2, 2, 12, 12);
        var big = new System.Drawing.Bitmap(app.ToBitmap(), 32, 32);
        using (var g = System.Drawing.Graphics.FromImage(big)) g.FillEllipse(brush, 17, 17, 15, 15);
        return (small, System.Drawing.Icon.FromHandle(big.GetHicon()));
    }

    static string ApoVersion()
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\EqualizerAPO");
        return key?.GetValue("DisplayVersion") as string ?? "—";
    }

    TextBlock Footer()
    {
        var footer = new TextBlock { FontSize = 11, Opacity = 0.7, Margin = new(16, 0, 16, 8), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        Lang.Bind(by => footer.Text = $"Sound Games FX {Current.ToString(2)}  •  {by}: Adriano Matos ({Lang.T("com a parceria do Claude")})  •  Equalizer APO {ApoVersion()} (GPL v2)", "Desenvolvido por");
        return footer;
    }
}
