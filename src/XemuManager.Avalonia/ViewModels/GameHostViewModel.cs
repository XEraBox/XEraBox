using CommunityToolkit.Mvvm.ComponentModel;

namespace XemuManager.Ui.ViewModels;

/// <summary>The game shown inside the app window (the "play inside XEraBox" option).</summary>
public partial class GameHostViewModel : ObservableObject
{
    public const string SettingKey = "playInside";

    [ObservableProperty] public partial bool IsActive { get; set; }
    [ObservableProperty] public partial string Title { get; set; } = "";

    /// <summary>The bar at the bottom: it goes away while the mouse is still.</summary>
    [ObservableProperty] public partial bool BarVisible { get; set; } = true;

    /// <summary>Raised when the game's window should be found and placed inside ours.</summary>
    public event Action<int>? Attach;
    public event Action? Detach;
    public event Action? CloseRequested;

    // Embedding another program's window is done with the Windows API
    public static bool Supported => OperatingSystem.IsWindows();

    public static bool Enabled => Supported && Services.AppSettings.Get(SettingKey, "0") == "1";

    public void Begin(int pid, string title)
    {
        Title = title;
        BarVisible = true;
        IsActive = true;
        Attach?.Invoke(pid);
    }

    public void End()
    {
        Detach?.Invoke();
        IsActive = false;
    }

    public void Close() => CloseRequested?.Invoke();
}
