using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using XemuManager.Core.Input;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Services;

/// <summary>
/// Lets a pad move around the app. It turns pad presses into the key presses the screens already understand,
/// so every screen works the same with a pad, the keyboard or the mouse, and none of them needs pad code.
/// The Guide button opens and closes Big Picture. Pads are only listened to while this window is in front.
/// </summary>
public sealed class PadMenuDriver
{
    private readonly IPadInput _pad;
    private readonly Window _window;
    private readonly ShellViewModel _shell;
    private static readonly string? PadLog = Environment.GetEnvironmentVariable("XEMU_PADLOG");   // development: writes what the pad does
    private PadSnapshot _lastLogged;
    private PadKind _lastKind;
    private readonly PadRepeater _repeater = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };

    // South is the bottom button: it accepts. East goes back, West is the favorite star.
    private static readonly Dictionary<PadButton, Key> Keys = new()
    {
        [PadButton.Up] = Key.Up, [PadButton.Down] = Key.Down, [PadButton.Left] = Key.Left, [PadButton.Right] = Key.Right,
        [PadButton.South] = Key.Enter, [PadButton.East] = Key.Escape, [PadButton.West] = Key.F,
        [PadButton.LeftShoulder] = Key.PageUp, [PadButton.RightShoulder] = Key.PageDown,
    };

    public PadMenuDriver(IPadInput pad, Window window, ShellViewModel shell)
    {
        _pad = pad;
        _window = window;
        _shell = shell;
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    private void Poll()
    {
        // The pad's kind decides which button symbols are drawn
        var kind = _pad.Kind;
        if (_shell.BigPicture.Kind != kind)
            _shell.BigPicture.Kind = kind;

        // While a game is shown inside the window, the pad belongs to the game
        if (_shell.GameHost.IsActive)
        {
            _repeater.Reset();
            return;
        }

        var snapshot = _pad.Read();
        if (PadLog is not null && (snapshot != _lastLogged || kind != _lastKind))
        {
            File.AppendAllText(PadLog, $"{DateTime.Now:HH:mm:ss.fff} kind={kind} buttons={snapshot.Buttons} lx={snapshot.LeftX} ly={snapshot.LeftY} active={_window.IsActive}\n");
            _lastLogged = snapshot;
            _lastKind = kind;
        }
        if (!_window.IsActive)
        {
            _repeater.Reset();
            return;
        }

        foreach (var button in _repeater.Update(snapshot, DateTime.UtcNow))
        {
            if (button == PadButton.Guide)
                _shell.ToggleBigPicture();
            else if (Keys.TryGetValue(button, out var key))
                Press(key);
        }
    }

    private void Press(Key key)
    {
        // Big Picture has its own shelf: the keys go there, wherever the focus was
        var bigPicture = _shell.IsBigPicture ? _window.FindControl<Views.BigPictureView>("BigPicture") : null;
        if (bigPicture is not null)
        {
            var shelf = bigPicture.FindControl<ListBox>("Shelf")!;
            if (_window.FocusManager?.GetFocusedElement() is not Visual focused || !bigPicture.IsVisualAncestorOf(focused))
                shelf.Focus();
        }
        else if (_window.FocusManager?.GetFocusedElement() is null)
        {
            // Nothing focused yet: the first press only picks a place to start
            _window.FocusManager?.TryMoveFocus(NavigationDirection.Next);
            return;
        }

        var target = (_window.FocusManager?.GetFocusedElement() as InputElement) ?? _window;
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, Source = target });
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = key, Source = target });
    }
}
