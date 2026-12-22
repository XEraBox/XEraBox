using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

namespace XemuManager.Ui.Platform;

/// <summary>
/// Shows the window of another program (xemu) inside ours. A plain Windows child window is made here;
/// the emulator's own window is then moved into it, stripped of its title bar and border.
/// </summary>
public class ProcessWindowHost : NativeControlHost
{
    private IntPtr _host;
    private IntPtr _game;
    private int _pid;
    private DispatcherTimer? _timer;
    private int _waited;

    /// <summary>Starts looking for the window of this process; it takes a moment to appear.</summary>
    public void Attach(int pid)
    {
        _pid = pid;
        _game = IntPtr.Zero;
        _waited = 0;
        _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(120), DispatcherPriority.Background, (_, _) => Tick());
        _timer.Start();
    }

    public void Detach()
    {
        _timer?.Stop();
        _game = IntPtr.Zero;
        _pid = 0;
    }

    /// <summary>Asks the game's window to close, like the X button would.</summary>
    public void RequestClose()
    {
        if (_game != IntPtr.Zero)
            PostMessage(_game, 0x0010, IntPtr.Zero, IntPtr.Zero);   // WM_CLOSE
    }

    protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
    {
        // WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN
        _host = CreateWindowEx(0, "STATIC", "", 0x40000000 | 0x10000000 | 0x02000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        return new PlatformHandle(_host, "HWND");
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        Detach();
        DestroyWindow(control.Handle);
        _host = IntPtr.Zero;
    }

    private void Tick()
    {
        if (_pid == 0 || _host == IntPtr.Zero)
            return;

        if (_game == IntPtr.Zero)
        {
            // Give up after about 25 seconds: the window stays separate then
            if (++_waited > 200)
            {
                _timer?.Stop();
                return;
            }

            try
            {
                using var process = Process.GetProcessById(_pid);
                process.Refresh();
                if (process.MainWindowHandle == IntPtr.Zero || !IsWindowVisible(process.MainWindowHandle))
                    return;
                _game = process.MainWindowHandle;
            }
            catch (ArgumentException)
            {
                Detach();   // already closed
                return;
            }

            // No title bar, no border, no menu: a bare child window
            var style = GetWindowLongPtr(_game, -16).ToInt64();
            style &= ~(0x00C00000L | 0x00040000L | 0x00020000L | 0x00010000L | 0x20000000L | 0x80000000L); // caption, sizebox, minimize, maximize, minimize, popup
            style |= 0x40000000L;   // WS_CHILD
            SetWindowLongPtr(_game, -16, new IntPtr(style));
            SetParent(_game, _host);
            ShowWindow(_game, 5);
        }

        if (!GetClientRect(_host, out var rect))
            return;
        MoveWindow(_game, 0, 0, rect.Right, rect.Bottom, true);
    }

    /// <summary>Hands the keyboard to the game, so a click on it works as it does in its own window.</summary>
    public void FocusGame()
    {
        if (_game != IntPtr.Zero)
            SetFocus(_game);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(int exStyle, string className, string name, int style, int x, int y, int w, int h,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
    [DllImport("user32.dll")] private static extern bool MoveWindow(IntPtr hwnd, int x, int y, int w, int h, bool repaint);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr SetFocus(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);
}
