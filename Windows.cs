using Microsoft.Win32;

namespace SoundGamesFX;

static class Windows
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool AutoStart
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("SoundGamesFX") != null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue("SoundGamesFX", $"\"{Environment.ProcessPath}\" --autostart");
            else k.DeleteValue("SoundGamesFX", false);
        }
    }
}
