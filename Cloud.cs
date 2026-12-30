using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;

namespace SoundGamesFX;

record Profile(double[] Volumes, double[] Eq, double[] EqMic = null);

class AccountPanel : StackPanel
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    readonly TextBox email = new(), name = new() { MaxLength = 30 };
    readonly PasswordBox password = new();
    readonly ComboBox list = new();
    readonly TextBlock info = new() { TextWrapping = TextWrapping.Wrap, Margin = new(0, 12, 0, 0) };
    string key, project, token, uid;
    Dictionary<string, Profile> profiles = new();

    public event Action LoggedIn;
    readonly StackPanel signIn = new(), saved = new();
    public static bool HasSession => File.Exists(SessionPath) && new FileInfo(SessionPath).Length > 0;

    public AccountPanel(Func<Profile> current, Action<Profile> apply)
    {
        MaxWidth = 460;
        HorizontalAlignment = HorizontalAlignment.Left;
        MinWidth = 320;
        Label(signIn, "E-mail", email);
        Label(signIn, "Senha (mínimo 6 caracteres)", password);
        Row(signIn, Btn("Entrar", () => Login("signInWithPassword")), Btn("Criar conta", () => Login("signUp")));
        if (!HasSession) Children.Add(signIn);
        Label(saved, "Perfis salvos", list);
        Label(saved, "Nome do perfil", name);
        if (HasSession) Children.Add(saved);
        list.SelectionChanged += (_, _) => { if (list.SelectedItem is string n) name.Text = n; };
        Row(saved,
            Btn("Salvar", async () =>
            {
                RequireLogin();
                var n = name.Text.Trim();
                if (n == "") throw new Exception("Digite o nome do perfil.");
                await Download();
                if (!profiles.ContainsKey(n) && profiles.Count >= 3)
                    throw new Exception("Limite de 3 perfis. Exclua um ou use um nome existente.");
                profiles[n] = current();
                await Upload();
                Refresh(n);
                info.Text = "Perfil salvo.";
            }),
            Btn("Carregar", async () =>
            {
                RequireLogin();
                if (list.SelectedItem is not string n) throw new Exception("Selecione um perfil.");
                await Download();
                if (!profiles.TryGetValue(n, out var p)) throw new Exception("Perfil nao encontrado.");
                apply(p);
                info.Text = "Perfil carregado.";
            }),
            Btn("Excluir", async () =>
            {
                RequireLogin();
                if (list.SelectedItem is not string n) throw new Exception("Selecione um perfil.");
                if (MessageBox.Show($"Excluir o perfil {n}?", "Sound Games FX", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                await Download();
                profiles.Remove(n);
                await Upload();
                Refresh(null);
                info.Text = "Perfil excluido.";
            }));
        Children.Add(info);
    }

    static void Label(Panel parent, string text, UIElement c)
    {
        var label = new TextBlock { Margin = new(0, 8, 0, 4) };
        Lang.Bind(t => label.Text = t, text);
        parent.Children.Add(label);
        parent.Children.Add(c);
    }

    static void Row(Panel parent, params Button[] buttons)
    {
        var row = new WrapPanel { Margin = new(0, 12, 0, 0) };
        foreach (var b in buttons) row.Children.Add(b);
        parent.Children.Add(row);
    }

    Button Btn(string text, Func<Task> action)
    {
        var b = new Button { Margin = new(0, 0, 8, 0), MinWidth = 100 };
        Lang.Bind(t => b.Content = t, text);
        b.Click += async (_, _) =>
        {
            IsEnabled = false;
            info.Text = "Aguarde...";
            try { await action(); }
            catch (Exception ex) { info.Text = ex.Message; }
            finally { IsEnabled = true; }
        };
        return b;
    }

    void RequireLogin()
    {
        if (token == null) throw new Exception("Entre na sua conta primeiro.");
    }

    void ReadConfig()
    {
        var c = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "firebase.json")));
        key = (string)c["apiKey"];
        project = (string)c["projectId"];
        if (key.StartsWith("COLE") || project.StartsWith("COLE"))
            throw new Exception("Preencha o arquivo firebase.json e compile novamente.");
    }

    async Task Login(string method)
    {
        ReadConfig();
        token = null;
        profiles = new();
        Refresh(null);
        var r = await http.PostAsJsonAsync(
            $"https://identitytoolkit.googleapis.com/v1/accounts:{method}?key={key}",
            new { email = email.Text.Trim(), password = password.Password, returnSecureToken = true });
        var body = JsonNode.Parse(await r.Content.ReadAsStringAsync());
        if (!r.IsSuccessStatusCode) throw new Exception("Falha no login: " + body?["error"]?["message"]);
        token = (string)body["idToken"];
        uid = (string)body["localId"];
        password.Clear();
        SaveSession((string)body["refreshToken"]);
        Children.Remove(signIn);
        if (!Children.Contains(saved)) Children.Insert(0, saved);
        LoggedIn?.Invoke();
        await Download();
        Refresh(null);
        info.Text = $"Conectado. {profiles.Count} de 3 perfis salvos.";
    }

    static readonly string SessionPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SoundGamesFX", "session.dat");

    // o token fica criptografado para o usuario do Windows; a senha nunca e gravada
    static void SaveSession(string refresh)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SessionPath));
        File.WriteAllBytes(SessionPath, ProtectedData.Protect(Encoding.UTF8.GetBytes(refresh), null, DataProtectionScope.CurrentUser));
    }

    public async Task Restore()
    {
        try
        {
            var bytes = File.Exists(SessionPath) ? File.ReadAllBytes(SessionPath) : null;
            if (bytes == null || bytes.Length == 0) return;
            ReadConfig();
            var refresh = Encoding.UTF8.GetString(ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser));
            var r = await http.PostAsync($"https://securetoken.googleapis.com/v1/token?key={key}",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "refresh_token", ["refresh_token"] = refresh }));
            if (!r.IsSuccessStatusCode)
            {
                if (!Children.Contains(signIn)) Children.Insert(0, signIn);
                throw new Exception("Sessão expirada. Entre novamente.");
            }
            var body = JsonNode.Parse(await r.Content.ReadAsStringAsync());
            token = (string)body["id_token"];
            uid = (string)body["user_id"];
            SaveSession((string)body["refresh_token"]);
            await Download();
            Refresh(null);
            info.Text = $"Conectado. {profiles.Count} de 3 perfis salvos.";
        }
        catch (Exception ex) { info.Text = ex.Message; }
    }

    HttpRequestMessage Request(HttpMethod method)
    {
        var m = new HttpRequestMessage(method,
            $"https://firestore.googleapis.com/v1/projects/{project}/databases/(default)/documents/users/{uid}");
        m.Headers.Authorization = new("Bearer", token);
        return m;
    }

    async Task Download()
    {
        var r = await http.SendAsync(Request(HttpMethod.Get));
        if (r.StatusCode == HttpStatusCode.NotFound) { profiles = new(); return; }
        if (!r.IsSuccessStatusCode) throw new Exception($"Erro ao buscar ({(int)r.StatusCode}). Entre novamente.");
        var doc = JsonNode.Parse(await r.Content.ReadAsStringAsync());
        profiles = JsonSerializer.Deserialize<Dictionary<string, Profile>>((string)doc["fields"]["data"]["stringValue"]);
    }

    async Task Upload()
    {
        var m = Request(HttpMethod.Patch);
        m.Content = JsonContent.Create(new { fields = new { data = new { stringValue = JsonSerializer.Serialize(profiles) } } });
        var r = await http.SendAsync(m);
        if (!r.IsSuccessStatusCode) throw new Exception($"Erro ao salvar ({(int)r.StatusCode}). Confira as regras do Firestore.");
    }

    void Refresh(string select)
    {
        list.ItemsSource = profiles.Keys.ToList();
        list.SelectedItem = select ?? profiles.Keys.FirstOrDefault();
    }
}
