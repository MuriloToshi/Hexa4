using System;
// Sons discretos e opcionais da interface. Desativados por padrão.
using System.IO;
using System.Media;

static class UiSounds
{
    static string SettingFile
    {
        get { return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados"), "sons_interface.txt"); }
    }
    public static bool Enabled { get { return File.Exists(SettingFile); } }
    public static void SetEnabled(bool enabled)
    {
        string file = SettingFile;
        if (enabled)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (!File.Exists(file)) File.WriteAllText(file, "1");
        }
        else if (File.Exists(file)) File.Delete(file);
    }
    public static void Selection()
    {
        if (Enabled) SystemSounds.Asterisk.Play();
    }
    public static void Launch()
    {
        if (Enabled) SystemSounds.Exclamation.Play();
    }
}
