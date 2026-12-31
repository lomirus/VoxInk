using System.Runtime.InteropServices;

namespace VoxInk;

sealed class Desktop : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct IconData
    {
        public int size; public nint hwnd; public uint id, flags, callback; public nint icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip;
        public uint state, stateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info;
        public uint timeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string infoTitle;
        public uint infoFlags;
        public Guid guid;
        public nint balloonIcon;
    }
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Input
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(10)] public ushort unicode;
        [FieldOffset(12)] public uint flags;
    }
    delegate nint Subclass(nint hwnd, uint msg, nint wp, nint lp, nuint id, nuint data);
    [DllImport("comctl32")] static extern bool SetWindowSubclass(nint h, Subclass proc, nuint id, nuint data);
    [DllImport("comctl32")] static extern bool RemoveWindowSubclass(nint h, Subclass proc, nuint id);
    [DllImport("comctl32")] static extern nint DefSubclassProc(nint h, uint msg, nint w, nint l);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIconW(uint command, ref IconData icon);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern nint LoadImageW(nint h, string path, int type, int w, int height, int flags);
    [DllImport("user32")] static extern bool DestroyIcon(nint icon);
    [DllImport("user32")] static extern bool RegisterHotKey(nint h, int id, uint mods, uint key);
    [DllImport("user32")] static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessageW(string name);
    [DllImport("user32")] static extern uint SendInput(uint n, Input[] data, int size);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] public static extern nint GetForegroundWindow();
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] public static extern uint GetDpiForWindow(nint h);
    [DllImport("user32")] static extern nint CreatePopupMenu();
    [DllImport("user32")] static extern bool DestroyMenu(nint menu);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool AppendMenuW(nint menu, uint flags, nuint id, string? label);
    [DllImport("user32")] static extern int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint hwnd, nint rect);
    [DllImport("user32")] static extern bool GetCursorPos(out System.Drawing.Point point);
    [DllImport("user32")] static extern bool PostMessageW(nint hwnd, uint message, nint w, nint l);
    delegate nint KeyProc(int code, nint message, nint data);
    [DllImport("user32")] static extern nint SetWindowsHookExW(int type, KeyProc proc, nint module, uint thread);
    [DllImport("user32")] static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32")] static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("kernel32")] static extern nint GetModuleHandleW(nint name);
    readonly KeyProc keyProc;
    readonly Action<CapsPress?> record;
    CapsPress? currentCaps;
    nint capsHook;
    public Shortcut Binding { get; private set; } = Shortcut.Load();
    public bool Held => !Binding.Caps && GetAsyncKeyState(Binding.Key) < 0;
    readonly Subclass hook;
    readonly uint taskbar = RegisterWindowMessageW("TaskbarCreated");
    IconData icon;
    public bool Tray { get; private set; }
    public bool Registered { get; private set; }
    public Desktop(nint h, Action show, Action settings, Action quit, Action<CapsPress?> record, Func<bool> goBack)
    {
        this.record = record;
        keyProc = CapsKey;
        icon = new()
        {
            size = Marshal.SizeOf<IconData>(),
            hwnd = h,
            id = 1,
            flags = 7,
            callback = 0x8060,
            tip = "VoxInk",
            icon = LoadImageW(0, Path.Combine(AppContext.BaseDirectory, "VoxInk.ico"), 1, 32, 32, 16)
        };
        hook = (hwnd, msg, w, l, _, _) =>
        {
            if (msg == 0x8060 && (l == 0x202 || l == 0x405)) { show(); return 0; }
            if (msg == 0x8060 && l == 0x205)
            {
                switch (Menu(hwnd))
                {
                    case 1: show(); break;
                    case 2: settings(); break;
                    case 3: quit(); break;
                }
                return 0;
            }
            // Mouse drivers can send a navigation command directly to the window.
            const uint WM_APPCOMMAND = 0x0319;
            const int APPCOMMAND_BROWSER_BACKWARD = 1;
            if (msg == WM_APPCOMMAND && ((l >> 16) & 0xFFF) == APPCOMMAND_BROWSER_BACKWARD && goBack())
                return 1;
            if (msg == 0x312 && w == 1) { record(null); return 0; }
            if (msg == taskbar) Tray = Shell_NotifyIconW(0, ref icon);
            return DefSubclassProc(hwnd, msg, w, l);
        };
        if (!SetWindowSubclass(h, hook, 1, 0)) throw new InvalidOperationException(Strings.TrayError);
        Tray = Shell_NotifyIconW(0, ref icon);
    }
    static int Menu(nint hwnd)
    {
        var menu = CreatePopupMenu();
        if (menu == 0) return 0;
        try
        {
            AppendMenuW(menu, 0, 1, Strings.TrayOpen);
            AppendMenuW(menu, 0, 2, Strings.TraySettings);
            AppendMenuW(menu, 0x800, 0, null);
            AppendMenuW(menu, 0, 3, Strings.TrayExit);
            GetCursorPos(out var pos);
            SetForegroundWindow(hwnd);
            int id = TrackPopupMenu(menu, 0x102, pos.X, pos.Y, 0, hwnd, 0);
            PostMessageW(hwnd, 0, 0, 0);
            return id;
        }
        finally { DestroyMenu(menu); }
    }

    // The callback only queues work. Injected taps pass straight through the hook.
    nint CapsKey(int code, nint message, nint data)
    {
        if (code < 0 || Marshal.ReadInt32(data) != 20 || (Marshal.ReadInt32(data, 8) & 16) != 0)
            return CallNextHookEx(0, code, message, data);
        if (message == 0x100 || message == 0x104)
        {
            if (currentCaps == null)
            {
                currentCaps = new CapsPress(Marshal.ReadInt32(data, 12));
                record(currentCaps);
            }
            return 1;
        }
        if (currentCaps is not { } press) return CallNextHookEx(0, code, message, data);
        currentCaps = null;
        if (press.ReleaseAsTap(Marshal.ReadInt32(data, 12)))
            SendInput(2, [new() { type = 1, key = 20 }, new() { type = 1, key = 20, flags = 2 }], 40);
        return 1;
    }
    public void Enable(bool active)
    {
        if (active == Registered) return;
        if (active)
        {
            if (Binding.Caps)
            {
                capsHook = SetWindowsHookExW(13, keyProc, GetModuleHandleW(0), 0);
                Registered = capsHook != 0;
            }
            else Registered = RegisterHotKey(icon.hwnd, 1, 0x4000 | Binding.Modifiers, (uint)Binding.Key);
        }
        else
        {
            if (capsHook != 0)
            {
                UnhookWindowsHookEx(capsHook);
                capsHook = 0;
                currentCaps?.Cancel();
                currentCaps = null;
            }
            else UnregisterHotKey(icon.hwnd, 1);
            Registered = false;
        }
    }
    public void Change(Shortcut next)
    {
        if (next == Binding) return;
        var old = Binding;
        var live = Registered;
        Enable(false);
        Binding = next;
        try
        {
            Enable(true);
            if (!Registered) throw new IOException(Strings.ShortcutConflict);
            if (!live) Enable(false);
            next.Save();
        }
        catch
        {
            Enable(false); Binding = old; Enable(live); throw;
        }
    }
    public bool NotifyTray()
    {
        var message = icon;
        message.flags = 0x10; // NIF_INFO, keep regular icon updates notification-free
        message.infoTitle = Strings.TrayTitle;
        message.info = Strings.TrayHint;
        message.infoFlags = 1;
        return Shell_NotifyIconW(1, ref message);
    }
    public void Tip(string value) { icon.tip = value; Shell_NotifyIconW(1, ref icon); }
    public static bool Insert(nint target, string text)
    {
        var input = new List<Input>();
        foreach (char c in text)
        {
            if (char.IsControl(c)) continue;
            input.Add(new() { type = 1, unicode = c, flags = 4 });
            input.Add(new() { type = 1, unicode = c, flags = 6 });
        }
        if (target == 0 || GetForegroundWindow() != target || input.Count == 0 ||
           new[] { 16, 17, 18, 91, 92 }.Any(k => GetAsyncKeyState(k) < 0)) return false;
        return SendInput((uint)input.Count, input.ToArray(), 40) == input.Count;
    }
    public void Dispose()
    {
        Enable(false);
        Shell_NotifyIconW(2, ref icon);
        RemoveWindowSubclass(icon.hwnd, hook, 1);
        DestroyIcon(icon.icon);
    }
}

sealed class TrayNotice
{
    bool sent;
    public void TryShow(string directory, Func<bool> notify)
    {
        var marker = Path.Combine(directory, "tray-notice.seen");
        if (sent || File.Exists(marker) || !notify()) return;
        sent = true;
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(marker, "1");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
