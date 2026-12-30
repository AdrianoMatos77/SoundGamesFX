using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using Forms = System.Windows.Forms;

namespace SoundGamesFX;

record Device(string Id, string Name) { public override string ToString() => Name; }

class Settings
{
    public string Mic { get; set; }
    public string Monitor { get; set; }
    public bool AutoStartSet { get; set; }
    public bool EqOn { get; set; } = true;
    public double[] Eq { get; set; } = new double[10];
    public double[] EqMic { get; set; } = new double[10];
    public bool[] Extra { get; set; } = new bool[4];
    public double Distance { get; set; }
    public double Immersion { get; set; }
    public double Transparency { get; set; }
    public int LanguageChoice { get; set; } // 0 = idioma do Windows
    public int Theme { get; set; }
    public int HotKey { get; set; }
    public int HotMods { get; set; }
    public int PhoneKey { get; set; }
    public int PhoneMods { get; set; }
}

partial class MainWindow : Window
{
    static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SoundGamesFX", "config2.json");

    static readonly (string Name, double[] Gains)[] Presets =
    {
        ("Plano", new double[] { 0,0,0,0,0,0,0,0,0,0 }),
        ("Passos (FPS)", new double[] { -6,-5,-3,-2,0,1,4,6,3,0 }),
        ("Graves fortes", new double[] { 6,5,4,2,0,0,0,0,0,0 }),
        ("Vozes claras", new double[] { -4,-3,-2,0,2,4,4,2,0,-1 }),
        ("Imersão", new double[] { 4,3,1,0,-1,0,1,2,3,3 }),
        ("Música", new double[] { 3,2,1,0,0,0,1,2,3,2 }),
        ("Filme", new double[] { 4,4,2,0,0,2,3,2,2,1 }),
        ("Rock", new double[] { 4,3,2,0,-1,0,2,3,3,3 }),
        ("Pop", new double[] { -1,0,2,3,4,3,1,0,-1,-1 }),
        ("Menos explosões", new double[] { -8,-7,-5,-3,0,1,3,4,2,0 }),
        ("Noite", new double[] { -5,-4,-2,0,1,2,2,0,-2,-4 }),
    };

    public bool Exiting;
    readonly MMDeviceEnumerator devices = new();
    readonly ComboBox monitor = new(), mic = new(), preset = new();
    readonly Slider[] eqSliders = new Slider[10];
    readonly Slider phonesVol = new() { Maximum = 100 }, micVol = new() { Maximum = 100 };
    readonly CheckBox phonesMute = new(), micMute = new();
    readonly TextBlock active = new() { FontWeight = FontWeights.SemiBold, Margin = new(0, 0, 0, 8) };
    bool editingMic;
    readonly Button phonesKey = new(), micKey = new();
    readonly TextBlock status = new() { Margin = new(16, 0, 16, 12), TextWrapping = TextWrapping.Wrap };
    readonly DispatcherTimer delay = new() { Interval = TimeSpan.FromMilliseconds(150) };
    readonly Forms.NotifyIcon tray = new();
    bool loading;
    Settings cfg = new();

    public MainWindow()
    {
        Title = "Sound Games FX";
        Width = Math.Min(760, SystemParameters.WorkArea.Width);
        Height = Math.Min(680, SystemParameters.WorkArea.Height);
        MinWidth = 520; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SetResourceReference(StyleProperty, typeof(Window));
        SetResourceReference(ForegroundProperty, "TextFillColorPrimaryBrush");
        SetupShell();
        try { cfg = JsonSerializer.Deserialize<Settings>(File.ReadAllText(ConfigPath)) ?? new(); } catch { }
        if (cfg.Eq?.Length != 10) cfg.Eq = new double[10];
        if (cfg.EqMic?.Length != 10) cfg.EqMic = new double[10];
        if (cfg.Extra?.Length != 4) cfg.Extra = new bool[4];
        if (!cfg.AutoStartSet)
        {
            Windows.AutoStart = true;
            cfg.AutoStartSet = true;
        }
        delay.Tick += (_, _) => { delay.Stop(); Apply(); };

        // largura fixa: o Viewbox encolhe tudo junto para caber na janela
        var main = new StackPanel { Width = 720 };
        var devicesGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        var phonesColumn = new StackPanel { Margin = new(0, 0, 8, 0) };
        var micColumn = new StackPanel { Margin = new(8, 0, 0, 0) };
        DeviceRow(phonesColumn, "Fone", monitor, phonesVol, phonesMute, phonesKey);
        phonesColumn.Children.Add(phonesMeter);
        DeviceRow(micColumn, "Microfone", mic, micVol, micMute, micKey);
        micColumn.Children.Add(micMeter);
        devicesGrid.Children.Add(phonesColumn);
        devicesGrid.Children.Add(micColumn);
        main.Children.Add(devicesGrid);

        var bar = new WrapPanel { Margin = new(0, 16, 0, 4) };
        var icon = new Button { Content = "\uE767", FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 20, Width = 52, Margin = new(0, 0, 12, 0) };
        Lang.Bind(t => icon.ToolTip = t, "Fone");
        foreach (var p in Presets) preset.Items.Add(Item(p.Name));
        preset.Width = 220;
        preset.Margin = new(0, 0, 12, 0);
        preset.SelectionChanged += (_, _) =>
        {
            if (loading || preset.SelectedIndex < 0) return;
            var gains = Presets[preset.SelectedIndex].Gains;
            for (int i = 0; i < 10; i++) eqSliders[i].Value = gains[i];
        };
        SetupPower();
        bar.Children.Add(icon);
        bar.Children.Add(preset);
        bar.Children.Add(power);
        ShowPower();
        main.Children.Add(bar);
        main.Children.Add(active);

        var phonesExtra = new WrapPanel();
        var micExtra = new WrapPanel { Visibility = Visibility.Collapsed };
        string[] extras = { "Reforço de graves", "Mais clareza", "Cortar ruído grave", "Realçar voz" };
        for (int i = 0; i < 4; i++)
        {
            int n = i;
            var box = new CheckBox { IsChecked = cfg.Extra[n], Margin = new(0, 0, 16, 0) };
            Lang.Bind(t => box.Content = t, extras[n]);
            box.Click += (_, _) => { cfg.Extra[n] = box.IsChecked == true; Changed(); };
            (n < 2 ? phonesExtra : micExtra).Children.Add(box);
        }
        var spatial = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Width = 720 };
        foreach (var (title, start, save) in new (string, double, Action<double>)[] {
            ("Distância", cfg.Distance, v => cfg.Distance = v), ("Desempenho ↔ Imersão", cfg.Immersion, v => cfg.Immersion = v) })
        {
            var column = new StackPanel { Margin = new(0, 0, 8, 0) };
            var slider = new Slider { Maximum = 100, Value = start };
            slider.ValueChanged += (_, _) => { save(slider.Value); Changed(); };
            Label(column, title);
            column.Children.Add(slider);
            spatial.Children.Add(column);
        }
        phonesExtra.Children.Add(spatial);
        main.Children.Add(phonesExtra);
        main.Children.Add(micExtra);
        icon.Click += (_, _) =>
        {
            editingMic = !editingMic;
            icon.Content = editingMic ? "\uE720" : "\uE767";
            icon.ToolTip = Lang.T(editingMic ? "Microfone" : "Fone");
            micExtra.Visibility = editingMic ? Visibility.Visible : Visibility.Collapsed;
            phonesExtra.Visibility = editingMic ? Visibility.Collapsed : Visibility.Visible;
            ShowEq();
        };

        var bands = new System.Windows.Controls.Primitives.UniformGrid { Columns = 10 };
        string[] names = { "31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k" };
        for (int i = 0; i < 10; i++)
        {
            int band = i;
            var value = new TextBlock { Text = "0 dB", HorizontalAlignment = HorizontalAlignment.Center };
            var slider = eqSliders[i] = new Slider
            {
                Orientation = Orientation.Vertical, Minimum = -12, Maximum = 12, Height = 160,
                TickFrequency = 1, IsSnapToTickEnabled = true, HorizontalAlignment = HorizontalAlignment.Center
            };
            slider.ValueChanged += (_, _) =>
            {
                value.Text = $"{slider.Value:+0;-0;0} dB";
                if (loading) return;
                Gains[band] = slider.Value;
                ShowActive();
                Changed();
            };
            var column = new StackPanel();
            column.Children.Add(value);
            column.Children.Add(slider);
            column.Children.Add(new TextBlock { Text = names[i], HorizontalAlignment = HorizontalAlignment.Center });
            bands.Children.Add(column);
        }
        main.Children.Add(bands);
        ShowEq();

        // menu oculto (≡)
        var account = new AccountPanel(
            () => new Profile(new[] { phonesVol.Value, 0, 0, micVol.Value }, (double[])cfg.Eq.Clone(), (double[])cfg.EqMic.Clone()),
            p =>
            {
                phonesVol.Value = p.Volumes[0];
                micVol.Value = p.Volumes[3];
                cfg.Eq = (double[])p.Eq.Clone();
                cfg.EqMic = (double[])(p.EqMic ?? new double[10]).Clone();
                ShowEq();
                Changed();
            });

        account.Width = 340;
        var menu = new StackPanel { Width = 340 };
        var right = new StackPanel { Width = 340, Margin = new(20, 0, 0, 0) };
        var columns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        columns.Children.Add(menu);
        columns.Children.Add(right);
        var boot = new CheckBox { IsChecked = Windows.AutoStart };
        Lang.Bind(t => boot.Content = t, "Iniciar com o Windows");
        boot.Click += (_, _) => Windows.AutoStart = boot.IsChecked == true;
        menu.Children.Add(boot);
        menu.Children.Add(MenuButton("Atualizar dispositivos", () => { cache.Clear(); LoadDevices(); Changed(); }));
        menu.Children.Add(MenuButton("Configurar Equalizer APO", ConfigureApo));
        menu.Children.Add(MenuButton("Som do Windows", () => Run("ms-settings:sound")));
        menu.Children.Add(MenuButton("Verificar atualização", () => _ = CheckUpdate(true)));
        var mainView = Fit(main);
        var menuView = Fit(columns);
        menuView.Visibility = Visibility.Collapsed;

        var burger = Burger();
        burger.Click += (_, _) =>
        {
            bool open = menuView.Visibility != Visibility.Visible;
            menuView.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            mainView.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        };

        var root = new DockPanel();
        DockPanel.SetDock(burger, Dock.Top);
        DockPanel.SetDock(status, Dock.Bottom);
        var footer = Footer();
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(burger);
        root.Children.Add(footer);
        root.Children.Add(status);
        var area = new Grid { Margin = new(16, 0, 16, 8) };
        area.Children.Add(mainView);
        area.Children.Add(menuView);
        root.Children.Add(area);

        if (AccountPanel.HasSession)
        {
            right.Children.Add(account);
            body.Content = root;
            _ = account.Restore();
        }
        else
        {
            // primeira instalação: só e-mail e senha
            account.HorizontalAlignment = HorizontalAlignment.Center;
            var login = Fit(account);
            login.VerticalAlignment = VerticalAlignment.Center;
            login.Margin = new(16);
            body.Content = login;
            account.LoggedIn += () =>
            {
                if (body.Content != login) return;
                login.Child = null;
                account.HorizontalAlignment = HorizontalAlignment.Left;
                right.Children.Add(account);
                body.Content = root;
            };
        }

        LoadDevices();
        StartExtras(menu);
        Apply();
        CreateTray();
        StartUpdates();
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) Hide(); };
    }

    double[] Gains => editingMic ? cfg.EqMic : cfg.Eq;

    public void Open()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    // o X só esconde; para encerrar, use Sair no ícone da bandeja
    protected override void OnClosing(CancelEventArgs e)
    {
        if (delay.IsEnabled) { delay.Stop(); Apply(); }
        Save();
        if (Exiting) tray.Dispose();
        else { e.Cancel = true; Hide(); }
        base.OnClosing(e);
    }

    void CreateTray()
    {
        tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
        tray.Text = "Sound Games FX";
        tray.ContextMenuStrip = new Forms.ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add("Abrir", null, (_, _) => Open());
        tray.ContextMenuStrip.Items.Add("Sair", null, (_, _) => Exit());
        tray.DoubleClick += (_, _) => Open();
        SetupTrayPower(tray.Icon);
        tray.Visible = true;
    }

    void Exit()
    {
        Exiting = true;
        Close();
        Application.Current.Shutdown();
    }

    static Viewbox Fit(UIElement child) => new()
    {
        Child = child, Stretch = System.Windows.Media.Stretch.Uniform,
        StretchDirection = StretchDirection.DownOnly, VerticalAlignment = VerticalAlignment.Top
    };

    static Button MenuButton(string text, Action action)
    {
        var b = new Button { Margin = new(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
        Lang.Bind(t => b.Content = t, text);
        b.Click += (_, _) => action();
        return b;
    }

    static void Run(string target) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true });

    void ConfigureApo()
    {
        try
        {
            var folder = EqApo.InstallPath;
            var tool = folder == null ? null : new[] { "DeviceSelector.exe", "Configurator.exe" }
                .Select(n => Path.Combine(folder, n)).FirstOrDefault(File.Exists);
            if (tool == null) Run("https://sourceforge.net/projects/equalizerapo/");
            // o Qt do APO procura os plugins na pasta atual, entao abre de dentro da pasta dele
            else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tool) { UseShellExecute = true, WorkingDirectory = folder });
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }

    void DeviceRow(Panel parent, string label, ComboBox box, Slider slider, CheckBox muted, Button shortcut)
    {
        Label(parent, label);
        Lang.Bind(t => muted.Content = t, "Mudo");
        parent.Children.Add(box);
        var row = new DockPanel { Margin = new(0, 6, 0, 0) };
        // da direita para a esquerda: atalho, mudo e a barra ocupa o resto
        shortcut.MinWidth = 76; shortcut.MaxWidth = 140; shortcut.FontSize = 11; shortcut.Padding = new(6, 3, 6, 3);
        muted.MinWidth = 0;
        muted.Margin = new(8, 0, 8, 0);
        DockPanel.SetDock(shortcut, Dock.Right);
        row.Children.Add(shortcut);
        DockPanel.SetDock(muted, Dock.Right);
        row.Children.Add(muted);
        row.Children.Add(slider);
        parent.Children.Add(row);

        // volume e mudo são os do próprio Windows
        slider.ValueChanged += (_, _) => Volume(box, v => v.MasterVolumeLevelScalar = (float)slider.Value / 100);
        muted.Click += (_, _) => Volume(box, v => v.Mute = muted.IsChecked == true);
        box.SelectionChanged += (_, _) =>
        {
            ReadVolume(box, slider, muted);
            if (loading || box.SelectedItem is not Device d) return;
            if (box == mic) cfg.Mic = d.Id; else cfg.Monitor = d.Id;
            Changed();
        };
    }

    void Volume(ComboBox box, Action<AudioEndpointVolume> action)
    {
        if (loading || box.SelectedItem is not Device d) return;
        try { action(devices.GetDevice(d.Id).AudioEndpointVolume); }
        catch (Exception ex) { status.Text = ex.Message; }
    }

    void ReadVolume(ComboBox box, Slider slider, CheckBox muted)
    {
        if (box.SelectedItem is not Device d) return;
        bool before = loading;
        loading = true;
        try
        {
            var v = devices.GetDevice(d.Id).AudioEndpointVolume;
            slider.Value = v.MasterVolumeLevelScalar * 100;
            muted.IsChecked = v.Mute;
        }
        catch (Exception ex) { status.Text = ex.Message; }
        loading = before;
    }

    void LoadDevices()
    {
        loading = true;
        Fill(monitor, DataFlow.Render, cfg.Monitor);
        Fill(mic, DataFlow.Capture, cfg.Mic);
        loading = false;
        cfg.Monitor ??= (monitor.SelectedItem as Device)?.Id;
        cfg.Mic ??= (mic.SelectedItem as Device)?.Id;
    }

    void Fill(ComboBox box, DataFlow flow, string saved)
    {
        var list = devices.EnumerateAudioEndPoints(flow, DeviceState.Active)
            .Select(d => new Device(d.ID, d.FriendlyName))
            .Where(d => !new[] { "CABLE", "VB-Audio", "SoundGamesFX" }.Any(d.Name.Contains)).ToList();
        box.ItemsSource = list;
        var standard = devices.HasDefaultAudioEndpoint(flow, Role.Multimedia)
            ? devices.GetDefaultAudioEndpoint(flow, Role.Multimedia).ID : null;
        // se o aparelho salvo estiver desconectado, não troca por outro sozinho
        box.SelectedItem = saved != null
            ? list.FirstOrDefault(d => d.Id == saved)
            : list.FirstOrDefault(d => d.Id == standard) ?? list.FirstOrDefault();
    }

    void ShowEq()
    {
        loading = true;
        for (int i = 0; i < 10; i++) eqSliders[i].Value = Gains[i];
        loading = false;
        ShowActive();
    }

    void ShowActive()
    {
        int n = Array.FindIndex(Presets, p => p.Gains.SequenceEqual(Gains));
        bool before = loading;
        loading = true;
        preset.SelectedIndex = -1;
        preset.SelectedIndex = n;
        loading = before;
        active.Text = Lang.T("Perfil ativo") + ": " + Lang.T(n < 0 ? "Personalizado" : Presets[n].Name);
    }

    void Changed()
    {
        delay.Stop();
        delay.Start();
    }

    void Apply()
    {
        try
        {
            EqApo.Write(cfg);
            status.Text = "";
        }
        catch (Exception ex) { status.Text = ex.Message; }
        Save();
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(cfg));
        }
        catch { }
    }
}
