using Avalonia;

namespace XemuManager.Ui;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // For development: XEMU_LOG=file writes Avalonia's own warnings there
        if (Environment.GetEnvironmentVariable("XEMU_LOG") is { Length: > 0 } log)
            System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.TextWriterTraceListener(log) { });
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        System.Diagnostics.Trace.Flush();
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace(Avalonia.Logging.LogEventLevel.Warning);
}
