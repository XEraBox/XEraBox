namespace XemuManager.Core.LibraryManager;

/// <summary>
/// "Searches" a fixed list of files, so single files go through the same scanner as folders.
/// </summary>
public class FileListSearchClient(IEnumerable<string> files) : ISearchClient
{
    public IEnumerable<string> Search(string query, Func<string, bool> predicate) =>
        files.Where(File.Exists).Where(predicate);
}
