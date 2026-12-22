using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using XemuManager.Core;
using XemuManager.Core.Localization;
using XemuManager.Core.Platform;

namespace XemuManager.Ui.Services;

/// <summary>The user's choices (language, theme, ...), saved next to the rest of the data.</summary>
public static class AppSettings
{
    private static readonly UserPreferences Saved = new(Path.Combine(AppPaths.Data, "preferences.json"));

    public static string Get(string key, string fallback) => Saved.Get(key) ?? fallback;

    public static void Set(string key, object value) => Saved.Set(key, value.ToString()!);
}

/// <summary>The language the user chose.</summary>
public static class AppLanguage
{
    private const string PreferenceKey = "language";

    // First start: the language of Windows if we have it, otherwise English
    public static void LoadSaved() => Loc.Use(AppSettings.Get(PreferenceKey, CultureInfo.CurrentUICulture.Name));

    public static void Save(string code) => AppSettings.Set(PreferenceKey, code);

    public static FlowDirection Direction =>
        Loc.Current.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
}

/// <summary>Dark, light, or the same as Windows.</summary>
public static class ThemeService
{
    private const string PreferenceKey = "theme";

    /// <summary>The saved choice: 0 dark, 1 light, 2 same as Windows</summary>
    public static int Saved => int.TryParse(AppSettings.Get(PreferenceKey, "0"), out var choice) ? choice : 0;

    public static void Apply(int choice, bool save = true)
    {
        if (save)
            AppSettings.Set(PreferenceKey, choice);

        Application.Current!.RequestedThemeVariant = choice switch
        {
            1 => ThemeVariant.Light,
            2 => ThemeVariant.Default,
            _ => ThemeVariant.Dark,
        };
    }
}

/// <summary>Messages on top of the window, so view models never need to know about windows.</summary>
public static class Dialogs
{
    public static Func<string, string, string?, string?, Task<bool>>? Show { get; set; }

    public static Task AlertAsync(string title, string message) =>
        Show is null ? Task.CompletedTask : OnUi(title, message, Loc.T("Common.Ok"), null);

    /// <returns>True if the user chose the yes button.</returns>
    public static Task<bool> AskAsync(string title, string message, string yes, string no) =>
        Show is null ? Task.FromResult(false) : OnUi(title, message, yes, no);

    // Callers may be on any thread (after a download, for instance); the window only works on the UI thread
    private static Task<bool> OnUi(string title, string message, string? yes, string? no) =>
        Dispatcher.UIThread.InvokeAsync(() => Show!(title, message, yes, no));
}

/// <summary>The window the app lives in. Pickers and shutdown need it.</summary>
public static class AppWindow
{
    public static Window? Main =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public static void Quit() =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    public static void Post(Action action) => Dispatcher.UIThread.Post(action);
}

/// <summary>File and folder choosing windows.</summary>
public interface IFilePicker
{
    /// <returns>The files the user chose; empty if they closed the window.</returns>
    Task<IReadOnlyList<string>> PickFilesAsync(string? title, bool multiple, params string[] extensions);
}

public class AvaloniaPickers : IFilePicker, IFolderPicker, IFolderOpener
{
    public async Task<IReadOnlyList<string>> PickFilesAsync(string? title, bool multiple, params string[] extensions)
    {
        if (AppWindow.Main?.StorageProvider is not { } storage)
            return [];

        var options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = multiple,
            FileTypeFilter = extensions.Length == 0
                ? null
                : [new FilePickerFileType("Files") { Patterns = extensions.Select(e => "*" + e).ToList() }],
        };

        var files = await storage.OpenFilePickerAsync(options);
        return files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }

    public async Task<string?> PickAsync()
    {
        if (AppWindow.Main?.StorageProvider is not { } storage)
            return null;

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions());
        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }

    public Task OpenAsync(string folder)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{folder}\"")
        {
            UseShellExecute = true,
        });
        return Task.CompletedTask;
    }
}
