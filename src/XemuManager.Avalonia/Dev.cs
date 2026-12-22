using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui;

/// <summary>
/// For development only. Start with XEMU_SHOOT=some\folder and the app walks through its pages,
/// saves a picture of each one and quits. Nothing happens without that variable.
/// </summary>
internal static class Dev
{
    public static void Run(Window window, IServiceProvider services)
    {
        // XEMU_GAMES=folder: this copy of the data then looks only in that folder (the folder is only read)
        if (Environment.GetEnvironmentVariable("XEMU_GAMES") is { Length: > 0 } games)
        {
            var db = services.GetRequiredService<XemuManager.Core.LibraryManager.LibraryDatabase>();
            var folders = XemuManager.Core.LibraryManager.PathStore.Folders(db);
            foreach (var old in folders.Load()) folders.Remove(old);
            foreach (var old in XemuManager.Core.LibraryManager.PathStore.Files(db).Load())
                XemuManager.Core.LibraryManager.PathStore.Files(db).Remove(old);
            folders.Add(games);
        }

        if (Environment.GetEnvironmentVariable("XEMU_PROBE") is { Length: > 0 } probe)
            window.Opened += async (_, _) =>
            {
                var log = new System.Text.StringBuilder();
                void Note(string what, object? src) { lock (log) log.AppendLine($"{DateTime.Now:ss.fff} {what} {src?.GetType().Name}"); File.WriteAllText(probe + ".events", log.ToString()); }
                window.AddHandler(Avalonia.Input.InputElement.PointerMovedEvent, (s, e) => Note("move", e.Source), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
                window.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, (s, e) => Note("press", e.Source), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
                window.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, (s, e) => Note("release", e.Source), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
                window.AddHandler(Avalonia.Input.InputElement.TappedEvent, (s, e) => Note("tapped", e.Source), Avalonia.Interactivity.RoutingStrategies.Bubble, true);
                await Task.Delay(25000);
                Dispatcher.UIThread.Post(() =>
                {
                    var text = new System.Text.StringBuilder();
                    var side = window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "SettingsItem").FirstOrDefault();
                    text.AppendLine($"SettingsItem found={side is not null} op={side?.Opacity} bounds={side?.Bounds} tb={side?.GetTransformedBounds()?.Bounds} vis={side?.IsEffectivelyVisible} hit={side?.IsHitTestVisible} enabled={side?.IsEffectivelyEnabled}");
                    text.AppendLine($"window size {window.Bounds}");
                    foreach (var (x, y) in new[] { (100.0, 199.0), (376.0, 135.0), (640.0, 400.0) })
                    {
                        text.AppendLine($"hit {x},{y}:");
                        var v = window.GetVisualAt(new Avalonia.Point(x, y));
                        for (var i = 0; v is not null && i < 8; i++, v = v.GetVisualParent())
                            text.AppendLine($"   {v.GetType().Name} name={(v as Control)?.Name} vis={v.IsVisible} op={v.Opacity}");
                    }
                    File.WriteAllText(probe, text.ToString());
                });
            };

        // XEMU_EMBED=program: after a few seconds it is started and shown inside the window as if it were the game
        // (the window stays on top at 50,50 so it can be photographed from outside, with no mouse use)
        if (Environment.GetEnvironmentVariable("XEMU_EMBED") is { Length: > 0 } embed)
            _ = Task.Run(async () =>
            {
                await Task.Delay(9000);
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    window.Topmost = true;
                    window.Position = new Avalonia.PixelPoint(50, 50);
                    var process = System.Diagnostics.Process.Start(embed)!;
                    services.GetRequiredService<XemuManager.Ui.ViewModels.ShellViewModel>().GameHost.Begin(process.Id, "Test game");
                });
            });

        if (Environment.GetEnvironmentVariable("XEMU_SHOOT") is not { Length: > 0 } folder)
            return;

        Directory.CreateDirectory(folder);
        window.Opened += async (_, _) =>
        {
            try
            {
                await Walk(window, services, folder);
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(folder, "error.txt"), ex.ToString());
            }
            Dispatcher.UIThread.Post(() => window.Close());
        };
    }

    private static async Task Walk(Window window, IServiceProvider services, string folder)
    {
        await Task.Delay(2500);
        Shoot(window, folder, "1-start");

        var shell = services.GetRequiredService<ShellViewModel>();
        if (shell.Current is WelcomeViewModel)
            return;

        var nav = services.GetRequiredService<Navigator>();
        foreach (var page in new[] { "Emulator", "Setup", "Settings", "Library" })
        {
            nav.Go(page);
            await Task.Delay(1200);
            Shoot(window, folder, "2-" + page);
            if (page == "Settings")
            {
                // The page is long: also a picture of its bottom
                window.GetVisualDescendants().OfType<ScrollViewer>().LastOrDefault()?.ScrollToEnd();
                await Task.Delay(500);
                Shoot(window, folder, "2-Settings-bottom");
            }
        }

        // Big Picture, with Xbox buttons as a pad would show them
        var shell2 = services.GetRequiredService<ShellViewModel>();
        shell2.BigPicture.Kind = Enum.TryParse<XemuManager.Core.Input.PadKind>(Environment.GetEnvironmentVariable("XEMU_PAD"), out var fake) ? fake : XemuManager.Core.Input.PadKind.Xbox;
        shell2.ToggleBigPicture();
        await Task.Delay(4000);
        Shoot(window, folder, "4-bigpicture");
        shell2.ToggleBigPicture();
        await Task.Delay(800);

        var library = services.GetRequiredService<LibraryViewModel>();
        if (library.Games.FirstOrDefault() is { } game)
        {
            nav.OpenDetails(game);
            await Task.Delay(1400);
            Shoot(window, folder, "3-detail");
        }
    }

    private static void Shoot(Window window, string folder, string name)
    {
        var size = window.ClientSize;
        var scale = window.RenderScaling;
        using var bitmap = new RenderTargetBitmap(
            new Avalonia.PixelSize((int)(size.Width * scale), (int)(size.Height * scale)),
            new Avalonia.Vector(96 * scale, 96 * scale));
        bitmap.Render(window);
        bitmap.Save(Path.Combine(folder, name + ".png"));
    }
}
