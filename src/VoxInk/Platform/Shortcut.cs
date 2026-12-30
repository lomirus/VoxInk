namespace VoxInk;

sealed record Shortcut(uint Modifiers, int Key)
{
    public static readonly Shortcut Default = new(0, 20);
    public static readonly string[] Prefix = ["", "Alt", "Ctrl", "Ctrl + Alt", "Shift", "Alt + Shift", "Ctrl + Shift", "Ctrl + Alt + Shift"];
    public static readonly int[] Keys = [20, .. Enumerable.Range(112, 11), .. Enumerable.Range(65, 26), .. Enumerable.Range(48, 10)];
    public bool Caps => Key == 20;
    public static string KeyName(int key) => key switch { 20 => "CapsLock", >= 112 => "F" + (key - 111), _ => ((char)key).ToString() };
    public string Label => (Modifiers == 0 ? "" : Prefix[Modifiers] + " + ") + KeyName(Key);
    public bool Valid => Keys.Contains(Key) && Modifiers < 8 &&
        (Caps ? Modifiers == 0 : Key >= 112 || (Modifiers & 3) != 0);
    static string Config => Path.Combine(Assets.Root, "shortcut.txt");
    public static Shortcut Parse(string text)
    {
        var fields = text.Split(',');
        if (fields.Length == 2 && uint.TryParse(fields[0], out var mods) && int.TryParse(fields[1], out int key))
        {
            var value = new Shortcut(mods, key);
            if (value.Valid) return value;
        }
        return Default;
    }
    public static Shortcut Load(string? path = null)
    {
        try { path ??= Config; return File.Exists(path) ? Parse(File.ReadAllText(path)) : Default; }
        catch (IOException) { return Default; }
        catch (UnauthorizedAccessException) { return Default; }
    }
    public void Save(string? path = null)
    {
        if (!Valid) throw new InvalidOperationException(Strings.InvalidShortcut);
        path ??= Config;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", $"{Modifiers},{Key}");
        File.Move(path + ".tmp", path, true);
    }
}

sealed class CapsPress
{
    public const int Delay = 300;
    long since;
    public bool Down { get; private set; }
    public int Sequence { get; private set; }
    public bool Press(long now)
    {
        if (Down) return false;
        Down = true; since = now; Sequence++; return true;
    }
    public bool Release(long now)
    {
        bool tap = Down && now - since < Delay;
        Reset(); return tap;
    }
    public void Reset() { Down = false; Sequence++; }
}
