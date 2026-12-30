using System.Threading;
using System.Windows;
namespace SoundGamesFX;
public partial class App : Application
{
    Mutex mutex;

    void OnStart(object sender, StartupEventArgs e)
    {
        // só uma cópia aberta: abrir de novo mostra a que está na bandeja
        var show = new EventWaitHandle(false, EventResetMode.AutoReset, "SoundGamesFX_show");
        mutex = new Mutex(true, "SoundGamesFX_mutex", out bool first);
        if (!first) { show.Set(); Shutdown(); return; }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var window = new MainWindow();
        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => Dispatcher.Invoke(window.Open), null, -1, false);
        SessionEnding += (_, _) => window.Exiting = true;
        if (!e.Args.Contains("--autostart") || !AccountPanel.HasSession) window.Open();
    }
}
