using XemuManager.Core.Localization;
namespace XemuManager.Desktop;

/// <summary>پیغام روی صفحه، تا ViewModel ها لازم نباشه صفحه رو بشناسن</summary>
public static class Dialogs
{
    public static Task AlertAsync(string title, string message) =>
        Shell.Current.DisplayAlertAsync(title, message, Loc.T("Common.Ok"));
}
