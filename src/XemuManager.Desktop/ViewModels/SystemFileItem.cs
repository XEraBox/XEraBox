using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace XemuManager.Desktop.ViewModels;

/// <summary>یک کارت توی صفحه System files</summary>
public partial class SystemFileItem(string kind, string title, string hint, string[] extensions) : ObservableObject
{
    public string Kind { get; } = kind;
    public string Title { get; } = title;
    public string Hint { get; } = hint;
    public string[] Extensions { get; } = extensions;

    [ObservableProperty] public partial string PathText { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsReady { get; set; }

    public string StatusText => IsReady ? Loc.T("Setup.Ready") : Loc.T("Setup.Required");
}
