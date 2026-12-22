using Avalonia.Controls;
using Avalonia.Input;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class LibraryView : UserControl
{
    public LibraryView()
    {
        InitializeComponent();
        // The page is built each time it is opened; scan again only if the folders changed
        Loaded += async (_, _) =>
        {
            if (DataContext is LibraryViewModel viewModel)
                await viewModel.AppearAsync();
        };
    }

    // One click: choose the game
    private void OnCardTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: GameCard card } && DataContext is LibraryViewModel viewModel)
            viewModel.SelectCommand.Execute(card);
    }

    // A pad or keyboard moved to a card: it is the chosen one. Enter plays it, Space opens its page.
    private void OnCardFocused(object? sender, Avalonia.Input.FocusChangedEventArgs e)
    {
        if (e.Source == sender && sender is Control { DataContext: GameCard card } && DataContext is LibraryViewModel viewModel)
            viewModel.SelectCommand.Execute(card);
    }

    private void OnCardKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source != sender || sender is not Control { DataContext: GameCard card } || DataContext is not LibraryViewModel viewModel)
            return;
        if (e.Key == Key.Enter)
            viewModel.PlayCommand.Execute(card);
        else if (e.Key == Key.Space)
            viewModel.OpenDetailsCommand.Execute(card);
        else
            return;
        e.Handled = true;
    }

    // Two clicks: the details page
    private void OnCardDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: GameCard card } && DataContext is LibraryViewModel viewModel)
            viewModel.OpenDetailsCommand.Execute(card);
    }
}
