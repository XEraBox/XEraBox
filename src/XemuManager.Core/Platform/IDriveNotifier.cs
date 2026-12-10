namespace XemuManager.Core.Platform;

// Things every operating system does in its own way. The app only knows these
// interfaces; each system gets its own implementation.

/// <summary>Tells the library when a drive is plugged in or removed.</summary>
public interface IDriveNotifier
{
    void Start();
}
