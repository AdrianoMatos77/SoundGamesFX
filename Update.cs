using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Threading;

namespace SoundGamesFX;

// Procura a versão nova nas Releases do GitHub; os ajustes ficam em %AppData% e não são tocados
partial class MainWindow
{
    static readonly HttpClient web = new() { Timeout = TimeSpan.FromMinutes(10) };
    readonly DispatcherTimer updateTimer = new() { Interval = TimeSpan.FromHours(6) };
    Version refused;
    bool checking;

    public static Version Current
    {
        get { var v = typeof(MainWindow).Assembly.GetName().Version; return new(v.Major, v.Minor, v.Build); }
    }

    void StartUpdates()
    {
        updateTimer.Tick += async (_, _) => await CheckUpdate(false);
        updateTimer.Start();
        _ = CheckUpdate(false);
    }

    async Task CheckUpdate(bool manual)
    {
        if (checking) return;
        checking = true;
        try
        {
            var config = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "update.json")));
            var repo = (string)config["repo"];
            if (repo.StartsWith("SEU_")) throw new Exception("Preencha o arquivo update.json.");

            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repo}/releases/latest");
            request.Headers.UserAgent.ParseAdd("SoundGamesFX");
            using var response = await web.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var release = JsonNode.Parse(await response.Content.ReadAsStringAsync());

            var tag = Version.Parse(((string)release["tag_name"]).TrimStart('v', 'V'));
            var latest = new Version(tag.Major, tag.Minor, Math.Max(tag.Build, 0));
            if (latest <= Current || (!manual && latest == refused))
            {
                if (manual) status.Text = Lang.T("Você já tem a versão mais nova");
                return;
            }
            var asset = release["assets"].AsArray().FirstOrDefault(a => (string)a["name"] == "SoundGamesFX_setup.exe")
                ?? throw new Exception("A versão publicada não tem o SoundGamesFX_setup.exe.");

            var bytes = await web.GetByteArrayAsync((string)asset["browser_download_url"]);
            // confere o arquivo baixado quando o GitHub informa o hash
            var digest = (string)asset["digest"];
            if (digest != null && !digest.Equals("sha256:" + Convert.ToHexString(SHA256.HashData(bytes)), StringComparison.OrdinalIgnoreCase))
                throw new Exception("O download da atualização veio corrompido.");
            var file = Path.Combine(Path.GetTempPath(), $"SoundGamesFX_{latest}.exe");
            await File.WriteAllBytesAsync(file, bytes);

            if (MessageBox.Show($"{Lang.T("Nova versão")} {latest}. {Lang.T("Instalar agora?")}", Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                refused = latest;
                return;
            }
            Save();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file, "/SILENT /NORESTART") { UseShellExecute = true });
            Exit();
        }
        catch (Exception ex) { if (manual) status.Text = ex.Message; }
        finally { checking = false; }
    }
}
