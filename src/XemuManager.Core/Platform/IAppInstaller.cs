namespace XemuManager.Core.Platform;

/// <summary>Installs a downloaded new version of the app over this one.</summary>
public interface IAppInstaller
{
    /// <summary>Starts the installer. The app must close right after.</summary>
    void Start(string installerPath);
}
