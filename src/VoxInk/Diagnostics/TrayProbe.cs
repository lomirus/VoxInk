using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
namespace VoxInk;

static class TrayProbe
{
    [DllImport("user32")] static extern bool PostMessageW(nint h, uint msg, nint wp, nint lp);
    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("user32")] static extern bool PostThreadMessageW(uint thread, uint msg, nint wp, nint lp);
    [DllImport("user32")] static extern nint ChildWindowFromPointEx(nint parent, System.Drawing.Point point, uint flags);

    internal static void MouseSide(nint window, bool forward)
    {
        // Only the preview window receives this synthetic XBUTTON click.
        var target = window;
        while (true)
        {
            var child = ChildWindowFromPointEx(target, new(100, 160), 3);
            if (child == target || child == 0) break;
            target = child;
        }
        if (target == 0) throw new InvalidOperationException("Missing preview target");
        int button = (forward ? 2 : 1) << 16;
        const int position = (160 << 16) | 100;
        PostMessageW(target, 0x020B, button | (forward ? 64 : 32), position);
        PostMessageW(target, 0x020C, button, position);
    }

    internal static void TrayExit(Window window, nint handle)
    {
        window.AppWindow.Hide();
        var thread = GetCurrentThreadId();
        // Send the tray callback and the menu mnemonic to this test instance only.
        PostMessageW(handle, 0x8060, 1, 0x205);
        _ = Task.Run(async () =>
        {
            await Task.Delay(450);
            PostThreadMessageW(thread, 0x102, 'x', 0);
            await Task.Delay(1200);
            PostThreadMessageW(thread, 0x100, 27, 0);
        });
        _ = Task.Delay(3000).ContinueWith(_ => window.DispatcherQueue.TryEnqueue(() =>
        {
            Environment.ExitCode = 3; Application.Current.Exit();
        }));
    }
}
