namespace XemuManager.Core.Platform;

public interface IFolderOpener
{
    /// <summary>Shows the folder in the system's file manager.</summary>
    Task OpenAsync(string folder);
}
