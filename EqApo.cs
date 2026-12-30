using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace SoundGamesFX;

// O Equalizer APO equaliza o dispositivo real e relê os arquivos sozinho quando mudam
static class EqApo
{
    static readonly int[] Bands = { 31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
    const string Include = "Include: soundgamesfx.txt";

    static string Value(string name)
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.OpenSubKey(@"SOFTWARE\EqualizerAPO");
        return key?.GetValue(name) as string;
    }

    public static string InstallPath => Value("InstallPath");
    public static bool Installed => Value("ConfigPath") != null;

    public static void Write(Settings s)
    {
        var folder = Value("ConfigPath") ?? throw new Exception("Equalizer APO não instalado. Abra o menu ≡ e clique em Configurar Equalizer APO.");
        var text = new StringBuilder();
        if (s.EqOn)
        {
            Add(text, s.Monitor, s.Eq, s.Extra[0] ? 6 : 0, s.Extra[1] ? 4 : 0);
            if (s.Monitor != null) Spatial(text, s.Immersion / 200, s.Distance / 250);
            Add(text, s.Mic, s.EqMic, 0, 0);
            if (s.Mic != null && s.Extra[2]) text.AppendLine("Filter: ON HP Fc 100 Hz");
            if (s.Mic != null && s.Extra[3]) text.AppendLine("Filter: ON PK Fc 3000 Hz Gain 4.0 dB Q 1.0");
        }
        File.WriteAllText(Path.Combine(folder, "soundgamesfx.txt"), text.ToString());

        var main = Path.Combine(folder, "config.txt");
        var old = File.Exists(main) ? File.ReadAllText(main) : "";
        if (old.Trim() == Include) return;
        var backup = main + ".bak";
        if (old != "" && !File.Exists(backup)) File.WriteAllText(backup, old);
        File.WriteAllText(main, Include + "\r\n");
    }

    static void Add(StringBuilder text, string id, double[] gains, double bass, double clarity)
    {
        // sem dispositivo escolhido nada é escrito, para não equalizar todos
        if (id == null) return;
        var c = CultureInfo.InvariantCulture;
        text.AppendLine("Device: " + id[id.LastIndexOf('{')..]);
        text.AppendLine(string.Format(c, "Preamp: {0:0.0} dB", -(Math.Max(0, gains.Max()) + Math.Max(bass, clarity))));
        if (bass > 0) text.AppendLine(string.Format(c, "Filter: ON LSC Fc 105 Hz Gain {0} dB Q 0.7", bass));
        if (clarity > 0) text.AppendLine(string.Format(c, "Filter: ON HSC Fc 8000 Hz Gain {0} dB Q 0.7", clarity));
        for (int i = 0; i < 10; i++)
            text.AppendLine(string.Format(c, "Filter: ON PK Fc {0} Hz Gain {1:0.0} dB Q 1.41", Bands[i], gains[i]));
    }

    // efeito espacial em estéreo: largura (imersão) e reflexão cruzada atrasada (distância)
    static void Spatial(StringBuilder text, double width, double echo)
    {
        if (width == 0 && echo == 0) return;
        var c = CultureInfo.InvariantCulture;
        var gain = 1 / (1 + 2 * width + echo);
        if (echo > 0)
        {
            text.AppendLine("Copy: DL=R DR=L");
            text.AppendLine("Channel: DL DR");
            text.AppendLine("Delay: 12 ms");
            text.AppendLine("Channel: all");
        }
        text.AppendLine(string.Format(c, "Copy: L={0:0.000}*L+{1:0.000}*R R={0:0.000}*R+{1:0.000}*L", (1 + width) * gain, -width * gain));
        if (echo > 0) text.AppendLine(string.Format(c, "Copy: L=L+{0:0.000}*DL R=R+{0:0.000}*DR", echo * gain));
    }
}
