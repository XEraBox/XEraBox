namespace XemuManager.Core.Platform;

public interface IFolderPicker
{
    /// <returns>The folder the user chose, or null if they closed the window.</returns>
    Task<string?> PickAsync();
}
