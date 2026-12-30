using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using NAudio.CoreAudioApi;

namespace SoundGamesFX;

partial class MainWindow
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

    readonly ProgressBar phonesMeter = new() { Height = 4, Maximum = 100 }, micMeter = new() { Height = 4, Maximum = 100 };
    // uma leitura leve a cada 60 ms, só com a janela visível
    readonly DispatcherTimer live = new() { Interval = TimeSpan.FromMilliseconds(60) };
    IntPtr handle;
    int capturing; // 0 = nenhum, 1 = microfone, 2 = fone

    void StartExtras(Panel menu)
    {
        live.Tick += (_, _) =>
        {
            Sync(monitor, phonesVol, phonesMute, phonesMeter);
            Sync(mic, micVol, micMute, micMeter);
        };
        IsVisibleChanged += (_, _) => { if (IsVisible) live.Start(); else live.Stop(); };

        handle = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(handle).AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == 0x0312)
            {
                if ((int)w == 1) ToggleMute(mic, micMute); else ToggleMute(monitor, phonesMute);
                handled = true;
            }
            return IntPtr.Zero;
        });
        Register();
        ShowShortcuts();
        micKey.Click += (_, _) => Capture(1, micKey);
        phonesKey.Click += (_, _) => Capture(2, phonesKey);
        PreviewKeyDown += (_, e) =>
        {
            if (capturing == 0) return;
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
            int id = capturing;
            capturing = 0;
            if (key != Key.Escape)
            {
                // Delete remove o atalho
                int vk = key == Key.Delete ? 0 : KeyInterop.VirtualKeyFromKey(key);
                int mods = (int)Keyboard.Modifiers;
                if (id == 1) { cfg.HotKey = vk; cfg.HotMods = mods; }
                else { cfg.PhoneKey = vk; cfg.PhoneMods = mods; }
                Save();
            }
            status.Text = "";
            Register();
            ShowShortcuts();
        };

        Label(menu, "Idioma");
        var language = new ComboBox();
        language.Items.Add(Item("Sistema"));
        foreach (var n in new[] { "Português (BR)", "English", "中文", "Español" }) language.Items.Add(new ComboBoxItem { Content = n });
        language.SelectedIndex = cfg.LanguageChoice;
        menu.Children.Add(language);
        Label(menu, "Tema");
        var theme = new ComboBox();
        foreach (var n in new[] { "Sistema", "Vermelho", "Amarelo", "Verde", "Azul", "Roxo", "Cinza" }) theme.Items.Add(Item(n));
        menu.Children.Add(theme);
        language.SelectionChanged += (_, _) =>
        {
            // ignora a troca temporária usada para atualizar o texto
            if (language.SelectedIndex < 0 || language.SelectedIndex == cfg.LanguageChoice) return;
            cfg.LanguageChoice = language.SelectedIndex;
            Lang.Set(LanguageIndex());
            int l = language.SelectedIndex;
            language.SelectedIndex = -1;
            language.SelectedIndex = l;
            int t = theme.SelectedIndex;
            theme.SelectedIndex = -1;
            theme.SelectedIndex = t;
            ShowEq();
            ShowShortcuts();
            Save();
        };
        theme.SelectionChanged += (_, _) =>
        {
            if (theme.SelectedIndex < 0) return;
            cfg.Theme = theme.SelectedIndex;
            ApplyTheme();
            Save();
        };
        theme.SelectedIndex = cfg.Theme;

        Label(menu, "Transparência");
        var alpha = new Slider { Minimum = 0, Maximum = 60, Value = cfg.Transparency };
        alpha.ValueChanged += (_, _) => { cfg.Transparency = alpha.Value; ApplyAlpha(); Save(); };
        menu.Children.Add(alpha);
        ApplyAlpha();
        Lang.Set(LanguageIndex());
        ShowEq();
        ShowShortcuts();
    }

    static ComboBoxItem Item(string pt)
    {
        var item = new ComboBoxItem();
        Lang.Bind(s => item.Content = s, pt);
        return item;
    }

    static void Label(Panel parent, string pt)
    {
        var text = new TextBlock { Margin = new(0, 8, 0, 2) };
        Lang.Bind(s => text.Text = s, pt);
        parent.Children.Add(text);
    }

    void Sync(ComboBox box, Slider slider, CheckBox muted, ProgressBar meter)
    {
        if (box.SelectedItem is not Device d) return;
        try
        {
            if (!cache.TryGetValue(d.Id, out var device)) cache[d.Id] = device = devices.GetDevice(d.Id);
            bool before = loading;
            loading = true;
            // não puxa o controle enquanto você o arrasta
            if (!slider.IsMouseCaptureWithin) slider.Value = device.AudioEndpointVolume.MasterVolumeLevelScalar * 100;
            muted.IsChecked = device.AudioEndpointVolume.Mute;
            loading = before;
            var peak = Math.Sqrt(device.AudioMeterInformation.MasterPeakValue) * 100;
            meter.Value = Math.Max(peak, meter.Value * 0.8);
        }
        catch { loading = false; cache.Remove(d.Id); }
    }

    readonly Dictionary<string, MMDevice> cache = new();

    int LanguageIndex() => cfg.LanguageChoice > 0 ? cfg.LanguageChoice - 1
        : System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "pt" => 0, "zh" => 2, "es" => 3, _ => 1
        };

    void Capture(int id, Button button)
    {
        capturing = id;
        UnregisterHotKey(handle, 1);
        UnregisterHotKey(handle, 2);
        ShowShortcuts();
        button.Content = "...";
        status.Text = Lang.T("Pressione as teclas (Esc cancela)");
    }

    void Register()
    {
        (int Key, int Mods)[] all = { (cfg.HotKey, cfg.HotMods), (cfg.PhoneKey, cfg.PhoneMods) };
        for (int i = 0; i < all.Length; i++)
        {
            UnregisterHotKey(handle, i + 1);
            if (all[i].Key != 0 && !RegisterHotKey(handle, i + 1, (uint)all[i].Mods | 0x4000, (uint)all[i].Key))
                status.Text = "Esse atalho já está em uso.";
        }
    }

    void ShowShortcuts()
    {
        Show(micKey, cfg.HotKey, cfg.HotMods);
        Show(phonesKey, cfg.PhoneKey, cfg.PhoneMods);

        static void Show(Button button, int vk, int mods)
        {
            var text = Lang.T("Atalho");
            if (vk != 0)
            {
                text = KeyInterop.KeyFromVirtualKey(vk).ToString();
                if (mods != 0) text = ((ModifierKeys)mods).ToString().Replace("Control", "Ctrl").Replace(", ", "+") + "+" + text;
            }
            button.Content = text;
            button.ToolTip = Lang.T("Atalho para mutar (Delete remove)");
        }
    }

    void ToggleMute(ComboBox box, CheckBox muted)
    {
        if (box.SelectedItem is not Device d) return;
        try
        {
            var volume = devices.GetDevice(d.Id).AudioEndpointVolume;
            volume.Mute = !volume.Mute;
            muted.IsChecked = volume.Mute;
            System.Media.SystemSounds.Asterisk.Play();
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }

    // o fundo segue o Windows; a cor do tema vai só nos botões e itens selecionáveis
    void ApplyTheme()
    {
        string[] colors = { null, "#ED3B20", "#F7FF00", "#317D24", "#3419E7", "#6F296E", "#808080" };
        int t = Math.Clamp(cfg.Theme, 0, colors.Length - 1);
        Application.Current.ThemeMode = ThemeMode.System;
        SetResourceReference(BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        Resources.Clear();
        phonesMeter.ClearValue(ForegroundProperty);
        micMeter.ClearValue(ForegroundProperty);
        if (t == 0) return;

        var color = (Color)ColorConverter.ConvertFromString(colors[t]);
        var fill = new SolidColorBrush(color);
        var hover = new SolidColorBrush(Color.FromArgb(215, color.R, color.G, color.B));
        var text = t == 2 ? Brushes.Black : Brushes.White;
        void Put(Brush brush, params string[] keys)
        {
            foreach (var key in keys) Resources[key] = brush;
        }
        Put(fill, "ButtonBackground", "SliderThumbBackground", "SliderTrackValueFill", "CheckBoxCheckBackgroundFillChecked",
            "ComboBoxItemPillFillBrush", "ProgressBarForeground");
        Put(hover, "ButtonBackgroundPointerOver", "ButtonBackgroundPressed", "SliderThumbBackgroundPointerOver", "SliderThumbBackgroundPressed",
            "SliderTrackValueFillPointerOver", "SliderTrackValueFillPressed", "CheckBoxCheckBackgroundFillCheckedPointerOver",
            "CheckBoxCheckBackgroundFillCheckedPressed");
        Put(text, "ButtonForeground", "ButtonForegroundPointerOver", "ButtonForegroundPressed", "CheckBoxCheckGlyphForeground");
        // o medidor define a própria cor, pois nem todo tema usa a chave acima
        phonesMeter.Foreground = micMeter.Foreground = fill;
    }

    void ApplyAlpha() => Opacity = 1 - Math.Clamp(cfg.Transparency, 0, 60) / 100;
}
