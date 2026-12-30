using Microsoft.Win32;

namespace VoxInk;

internal sealed class AppOptions(string folder)
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command => $"\"{Environment.ProcessPath}\"";
    public bool AtLogin
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return string.Equals(key?.GetValue("VoxInk") as string, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue("VoxInk", Command);
            else key.DeleteValue("VoxInk", false);
        }
    }

    public bool InTray
    {
        get => File.Exists(Path.Combine(folder, "start-in-tray"));
        set => SetFlag("start-in-tray", value);
    }
    public bool LoadModel
    {
        get => !File.Exists(Path.Combine(folder, "disable-auto-load-model"));
        set => SetFlag("disable-auto-load-model", !value);
    }
    public bool ChineseTypography
    {
        get => !File.Exists(Path.Combine(folder, "disable-chinese-typography"));
        set => SetFlag("disable-chinese-typography", !value);
    }
    public bool ConvertNumbers
    {
        get => !File.Exists(Path.Combine(folder, "disable-convert-chinese-numbers"));
        set => SetFlag("disable-convert-chinese-numbers", !value);
    }
    void SetFlag(string name, bool enabled)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        if (enabled) File.WriteAllText(path, "1");
        else File.Delete(path);
    }
}
