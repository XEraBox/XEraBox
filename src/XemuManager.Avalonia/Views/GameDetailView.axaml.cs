using Avalonia.Controls;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class GameDetailView : UserControl
{
    public GameDetailView()
    {
        InitializeComponent();
        // The stats may have changed while a game was being played
        Loaded += (_, _) => (DataContext as GameDetailViewModel)?.ShowStats();
    }
}
