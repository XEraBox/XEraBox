using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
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
        if (!OperatingSystem.IsWindows())
            return;

        _pid = pid;
        _game = IntPtr.Zero;
        _waited = 0;
        _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(60), DispatcherPriority.Background, (_, _) => Tick());
        _timer.Start();
    }

    /// <summary>Raised with true when the mouse has been still for a while, and with false when it moves again.</summary>
    public event Action<bool>? IdleChanged;

    private const int IdleMilliseconds = 3000;
    private Point _lastCursor;
    private long _lastMove;
    private bool _idle;
    private bool _cursorHidden;

    public void Detach()
    {
        WakeUp();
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
        if (!OperatingSystem.IsWindows())
            return base.CreateNativeControlCore(parent);

        // WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN
        _host = CreateWindowEx(0, "STATIC", "", 0x40000000 | 0x10000000 | 0x02000000, 0, 0, 10, 10, parent.Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        return new PlatformHandle(_host, "HWND");
    }

    protected override void DestroyNativeControlCore(IPlatformHandle control)
    {
        if (!OperatingSystem.IsWindows())
        {
            base.DestroyNativeControlCore(control);
            return;
        }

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

        // The game only gets the mouse and keys once it has the keyboard focus. A click on a window of
        // another program does not always give it, so it is given while the pointer is over the game.
        if (GetCursorPos(out var cursor) && GetForegroundWindow() is var front && front != IntPtr.Zero
            && GetAncestor(_host, 2) == front && GetFocus() != _game)
        {
            var under = WindowFromPoint(cursor);
            if (under == _game || IsChild(_game, under))
                SetFocus(_game);
        }

        WatchMouse();
    }

    // Mouse still for 3 seconds: hide the cursor (over the game) and tell the window to hide its bar
    private void WatchMouse()
    {
        if (!GetCursorPos(out var cursor))
            return;

        if (cursor.X != _lastCursor.X || cursor.Y != _lastCursor.Y)
        {
            _lastCursor = cursor;
            _lastMove = Environment.TickCount64;
            if (_idle)
                WakeUp();
            return;
        }

        if (!_idle && Environment.TickCount64 - _lastMove > IdleMilliseconds)
        {
            _idle = true;
            var under = WindowFromPoint(cursor);
            if (!_cursorHidden && (under == _game || IsChild(_game, under)))
            {
                // the mouse arrow of this window group is counted: every hide is paired with a show
                ShowCursor(false);
                _cursorHidden = true;
            }
            IdleChanged?.Invoke(true);
        }
    }

    private void WakeUp()
    {
        if (_cursorHidden)
        {
            ShowCursor(true);
            _cursorHidden = false;
        }
        if (_idle)
        {
            _idle = false;
            IdleChanged?.Invoke(false);
        }
        _lastMove = Environment.TickCount64;
    }

    /// <summary>Where the game area is on the screen, in pixels.</summary>
    public bool TryGetScreenRect(out PixelRect rect)
    {
        rect = default;
        if (!OperatingSystem.IsWindows() || _host == IntPtr.Zero || !GetWindowRect(_host, out var r))
            return false;
        rect = new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        return true;
    }

    /// <summary>Hands the keyboard to the game, so a click on it works as it does in its own window.</summary>
    public void FocusGame()
    {
        if (_game != IntPtr.Zero)
            SetFocus(_game);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern int ShowCursor(bool show);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hwnd, int flags);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent, IntPtr window);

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
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr SetFocus(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);
}
