using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;

namespace XemuManager.Ui.Platform;

/// <summary>
/// Notices a drive (USB stick, external disk) that comes or goes, on any system, by looking at the list of
/// ready drives every few seconds. LibraryWatcher then looks at the game folders again.
/// </summary>
public class PollingDriveNotifier(LibraryWatcher library) : IDriveNotifier
{
    private Timer? _timer;
    private string _seen = "";

    public void Start()
    {
        if (_timer is not null)
            return;

        _seen = Snapshot();
        _timer = new Timer(_ => Look(), null, TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4));
    }

    private static string Snapshot()
    {
        try
        {
            return string.Join('|', DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => d.Name).Order());
        }
        catch (IOException)
        {
            return "";
        }
    }

    private void Look()
    {
        var now = Snapshot();
        if (now == _seen)
            return;
        _seen = now;
        _ = CheckAsync();
    }

    // A drive that was just plugged in can take a few seconds before it can be read
    private async Task CheckAsync()
    {
        foreach (var seconds in new[] { 0, 2, 5 })
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds));
            library.CheckDrives();
        }
    }
}
