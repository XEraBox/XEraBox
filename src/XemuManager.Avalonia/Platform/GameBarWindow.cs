using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using XemuManager.Core.Localization;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Platform;

/// <summary>
/// The bar with the game's name and the Stop button. The game is a real window of its own, which hides anything
/// drawn inside ours, so the bar is a small borderless window floating over the bottom of the game. The game
/// keeps its full size. It shows while the mouse moves and goes away after a few seconds.
/// </summary>
public sealed class GameBarWindow : Window
{
    private const double BarHeight = 52;
    private readonly ProcessWindowHost _host;
    private readonly GameHostViewModel _game;
    private readonly Window _owner;
    private readonly DispatcherTimer _follow;

    public GameBarWindow(Window owner, ProcessWindowHost host, GameHostViewModel game)
    {
        _owner = owner;
        _host = host;
        _game = game;

        WindowDecorations = WindowDecorations.None;
        ShowInTaskbar = false;
        CanResize = false;
        ShowActivated = false;
        Height = BarHeight;
        Background = Application.Current?.FindResource("XSidebar") as IBrush ?? Brushes.Black;

        var title = new TextBlock
        {
            Text = game.Title,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Application.Current?.FindResource("XText") as IBrush ?? Brushes.White,
        };
        var stop = new Button { Content = Loc.T("Play.Stop"), VerticalAlignment = VerticalAlignment.Center };
        stop.Click += (_, _) => game.Close();
        var row = new Grid { Margin = new Thickness(16, 0), ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(title);
        Grid.SetColumn(stop, 1);
        row.Children.Add(stop);
        Content = row;

        _follow = new DispatcherTimer(TimeSpan.FromMilliseconds(60), DispatcherPriority.Background, (_, _) => Follow());
        _game.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GameHostViewModel.BarVisible))
                Follow();
        };
    }

    public void Begin()
    {
        Follow();
        _follow.Start();
    }

    public void End()
    {
        _follow.Stop();
        Close();
    }

    // Keeps the bar on the bottom edge of the game, wherever our window is
    private void Follow()
    {
        if (!_host.TryGetScreenRect(out var area) || area.Width < 50 || !_owner.IsVisible)
        {
            if (IsVisible) Hide();
            return;
        }

        if (!_game.BarVisible)
        {
            if (IsVisible) Hide();
            return;
        }

        var scale = _owner.RenderScaling;
        Width = area.Width / scale;
        var height = (int)Math.Round(BarHeight * scale);
        Position = new PixelPoint(area.X, area.Y + area.Height - height);
        if (!IsVisible)
            Show(_owner);
    }
}
