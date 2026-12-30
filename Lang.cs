namespace SoundGamesFX;

static class Lang
{
    static int current;
    static readonly List<Action> updates = new();

    // português; inglês | chinês | espanhol
    static readonly Dictionary<string, string> Map = new()
    {
        ["Fone"] = "Headphones|耳机|Auriculares", ["Microfone"] = "Microphone|麦克风|Micrófono", ["Mudo"] = "Mute|静音|Silencio",
        ["Verificar atualização"] = "Check for updates|检查更新|Buscar actualización",
        ["Você já tem a versão mais nova"] = "You have the latest version|已是最新版本|Ya tienes la última versión",
        ["Nova versão"] = "New version|新版本|Nueva versión", ["Instalar agora?"] = "Install now?|现在安装？|¿Instalar ahora?",
        ["Desenvolvido por"] = "Developed by|开发者|Desarrollado por", ["com a parceria do Claude"] = "in partnership with Claude|与 Claude 合作|en colaboración con Claude", ["Perfil ativo"] = "Active profile|当前配置|Perfil activo",
        ["Personalizado"] = "Custom|自定义|Personalizado", ["Plano"] = "Flat|平直|Plano", ["Passos (FPS)"] = "Footsteps (FPS)|脚步声 (FPS)|Pasos (FPS)",
        ["Graves fortes"] = "Heavy bass|重低音|Graves fuertes", ["Vozes claras"] = "Clear voices|清晰人声|Voces claras", ["Imersão"] = "Immersion|沉浸|Inmersión",
        ["Música"] = "Music|音乐|Música", ["Filme"] = "Movie|电影|Película", ["Rock"] = "Rock|摇滚|Rock", ["Pop"] = "Pop|流行|Pop",
        ["Menos explosões"] = "Fewer explosions|减弱爆炸声|Menos explosiones", ["Noite"] = "Night|夜间|Noche",
        ["Distância"] = "Distance|距离|Distancia", ["Desempenho ↔ Imersão"] = "Performance ↔ Immersion|性能 ↔ 沉浸|Rendimiento ↔ Inmersión",
        ["Reforço de graves"] = "Bass boost|低音增强|Refuerzo de graves", ["Mais clareza"] = "More clarity|更清晰|Más claridad",
        ["Cortar ruído grave"] = "Cut low rumble|消除低频噪声|Cortar ruido grave", ["Realçar voz"] = "Enhance voice|增强人声|Realzar voz",
        ["Atalho"] = "Shortcut|快捷键|Atajo",
        ["Atalho para mutar (Delete remove)"] = "Mute shortcut (Delete removes)|静音快捷键（Delete 删除）|Atajo de silencio (Supr lo quita)",
        ["Pressione as teclas (Esc cancela)"] = "Press keys (Esc cancels)|按下按键（Esc 取消）|Pulse teclas (Esc cancela)",
        ["Idioma"] = "Language|语言|Idioma", ["Tema"] = "Theme|主题|Tema", ["Transparência"] = "Transparency|透明度|Transparencia",
        ["Sistema"] = "System|系统|Sistema", ["Vermelho"] = "Red|红色|Rojo", ["Amarelo"] = "Yellow|黄色|Amarillo",
        ["Verde"] = "Green|绿色|Verde", ["Azul"] = "Blue|蓝色|Azul", ["Cinza"] = "Gray|灰色|Gris", ["Roxo"] = "Purple|紫色|Morado",
        ["Iniciar com o Windows"] = "Start with Windows|开机启动|Iniciar con Windows",
        ["Atualizar dispositivos"] = "Refresh devices|刷新设备|Actualizar dispositivos",
        ["Configurar Equalizer APO"] = "Configure Equalizer APO|配置 Equalizer APO|Configurar Equalizer APO",
        ["Som do Windows"] = "Windows sound|Windows 声音|Sonido de Windows",
        ["E-mail"] = "Email|邮箱|Correo", ["Senha (mínimo 6 caracteres)"] = "Password (min. 6)|密码（至少6位）|Contraseña (mín. 6)",
        ["Entrar"] = "Sign in|登录|Entrar", ["Criar conta"] = "Create account|注册|Crear cuenta",
        ["Perfis salvos"] = "Saved profiles|已保存配置|Perfiles guardados", ["Nome do perfil"] = "Profile name|配置名称|Nombre del perfil",
        ["Salvar"] = "Save|保存|Guardar", ["Carregar"] = "Load|加载|Cargar", ["Excluir"] = "Delete|删除|Eliminar",
    };

    public static string T(string pt) => current > 0 && Map.TryGetValue(pt, out var v) ? v.Split('|')[current - 1] : pt;

    public static void Bind(Action<string> set, string pt)
    {
        Action update = () => set(T(pt));
        updates.Add(update);
        update();
    }

    public static void Set(int language)
    {
        current = language;
        foreach (var u in updates) u();
    }
}
