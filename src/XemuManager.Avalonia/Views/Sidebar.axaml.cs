using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Transformation;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class Sidebar : UserControl
{
    private static readonly string[] Pages = ["Library", "Emulator", "Setup", "Settings"];

    private const double Pitch = 44;   // item height 40 + space 4

    private Navigator? _navigator;

    public Sidebar()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_navigator is not null)
            _navigator.PropertyChanged -= OnNavigatorChanged;

        _navigator = (DataContext as MainViewModel)?.Nav;
        if (_navigator is null)
            return;

        _navigator.PropertyChanged += OnNavigatorChanged;
        Show(_navigator.Active);
    }

    private void OnNavigatorChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Navigator.Active) && _navigator is not null)
            Show(_navigator.Active);
    }

    // Lights the item of the open page, and slides the lit background to it
    private void Show(string active)
    {
        foreach (var (name, item) in new[]
                 {
                     ("Library", LibraryItem), ("Emulator", EmulatorItem), ("Setup", SetupItem), ("Settings", SettingsItem),
                 })
            item.Classes.Set("active", name == active);

        var index = Math.Max(0, Array.IndexOf(Pages, active));
        Pill.RenderTransform = TransformOperations.Parse($"translateY({index * Pitch}px)");
    }

    // A pad or the keyboard: Enter or Space opens the focused item
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Enter or Key.Space && e.Source is Control { Tag: string page })
        {
            Open(page);
            e.Handled = true;
        }
    }

    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { Tag: string page })
            Open(page);
    }

    private void Open(string page)
    {
        if (page == "BigPicture")
            (DataContext as MainViewModel)?.BigPictureCommand.Execute(null);
        else
            _navigator?.Go(page);
    }
}
