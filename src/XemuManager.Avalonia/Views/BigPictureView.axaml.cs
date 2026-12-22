using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class BigPictureView : UserControl
{
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(10) };

    public BigPictureView()
    {
        InitializeComponent();

        _clock.Tick += (_, _) => Clock.Text = DateTime.Now.ToString("HH:mm");
        Clock.Text = DateTime.Now.ToString("HH:mm");

        // Keys reach here through the window (MainWindow passes them on), from the keyboard and from PadMenuDriver

        // When Big Picture opens: start on the shelf, so the pad and arrow keys work at once
        PropertyChanged += (_, e) =>
        {
            if (e.Property != IsVisibleProperty || e.NewValue is not true)
                return;
            _clock.Start();
            Dispatcher.UIThread.Post(() =>
            {
                if (Shelf.SelectedItem is null && Shelf.ItemCount > 0)
                    Shelf.SelectedIndex = 0;
                Shelf.Focus();
                if (Shelf.SelectedItem is not null)
                    Shelf.ScrollIntoView(Shelf.SelectedItem);
            }, DispatcherPriority.Loaded);
        };
        Shelf.SelectionChanged += (_, _) =>
        {
            if (Shelf.SelectedItem is not null)
                Shelf.ScrollIntoView(Shelf.SelectedItem);
        };
    }

    /// <summary>Handles a key while Big Picture is open, wherever the focus happens to be.</summary>
    public void HandleKey(KeyEventArgs e)
    {
        if (DataContext is not BigPictureViewModel vm || !IsVisible)
            return;

        // The shelf has the focus from now on
        if (!Shelf.IsKeyboardFocusWithin)
            Shelf.Focus();

        switch (e.Key)
        {
            case Key.Left:
            case Key.Right:
                if (Shelf.ItemCount > 0)
                    Shelf.SelectedIndex = Math.Clamp(Shelf.SelectedIndex + (e.Key == Key.Right ? 1 : -1), 0, Shelf.ItemCount - 1);
                break;
            case Key.Enter:
                vm.Library.PlayCommand.Execute(vm.Library.SelectedGame);
                break;
            case Key.F:
                vm.Library.ToggleFavorite(vm.Library.SelectedGame);
                break;
            case Key.PageUp:
                vm.Library.CycleFilter(-1);
                break;
            case Key.PageDown:
                vm.Library.CycleFilter(1);
                break;
            case Key.Escape:
                (TopLevel.GetTopLevel(this)?.DataContext as ShellViewModel)?.ToggleBigPicture();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void OnCoverDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is BigPictureViewModel vm && sender is Control { DataContext: GameCard card })
            vm.Library.PlayCommand.Execute(card);
    }
}
