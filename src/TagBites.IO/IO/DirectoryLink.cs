namespace TagBites.IO;

/// <summary>
/// Provides a mechanism for linking to the directory.
/// This class cannot be inherited.
/// </summary>
[PublicAPI]
public sealed class DirectoryLink : FileSystemStructureLink
{
    /// <inheritdoc />
    public override FileSystemLinkType Type => FileSystemLinkType.Directory;

    internal DirectoryLink(FileSystem fileSystem, string fullName)
        : base(fileSystem, fullName)
    { }
    internal DirectoryLink(FileSystem fileSystem, IFileSystemStructureLinkInfo info)
        : base(fileSystem, info)
    { }


    /// <summary>
    /// Returns a link to the file/directory with specified relative full name.
    /// </summary>
    /// <param name="relativeFullName"></param>
    /// <returns>A <see cref="FileSystemStructureLink"/> object representing a link to the file/directory.</returns>
    public FileSystemStructureLink? GetExistingLink(string relativeFullName)
    {
        var fullName = FileSystem.CombinePathInternal(FullName, relativeFullName);
        return IsThisDirectory(relativeFullName, fullName)
            ? this
            : FileSystem.GetExisting(fullName);
    }
    /// <summary>
    /// Returns a link to the file/directory with specified relative full name.
    /// </summary>
    /// <param name="relativeFullName"></param>
    /// <returns>A <see cref="Task"/> of <see cref="FileSystemStructureLink"/> object representing a link to the file/directory.</returns>
    public Task<FileSystemStructureLink?> GetExistingLinkAsync(string relativeFullName)
    {
        var fullName = FileSystem.CombinePathInternal(FullName, relativeFullName);
        return IsThisDirectory(relativeFullName, fullName)
            ? Task.FromResult((FileSystemStructureLink?)this)
            : FileSystem.GetExistingAsync(fullName);
    }

    /// <summary>
    /// Returns a link to the file with specified relative full name.
    /// </summary>
    /// <param name="relativeFileName">The name of file under the <see cref="FileSystemStructureLink.FullName"/>.</param>
    /// <returns>A <see cref="FileLink"/> object representing a link to a file.</returns>
    public FileLink GetFile(string relativeFileName)
    {
        PathUtils.ArgumentEndsWithName(relativeFileName, nameof(relativeFileName));

        var fullName = FileSystem.CombinePathInternal(FullName, relativeFileName);
        return IsThisDirectory(relativeFileName, fullName)
            ? new FileLink(FileSystem, new FileSystem.ExistsAsDifferentFileSystemLinkInfo(fullName, true))
            : FileSystem.GetFile(fullName);
    }
    /// <summary>
    /// Returns a link to the file with specified relative full name.
    /// </summary>
    /// <param name="relativeFileName">The name of file under the <see cref="FileSystemStructureLink.FullName"/>.</param>
    /// <returns>A <see cref="Task"/> of <see cref="FileLink"/> object representing a link to a file.</returns>
    public Task<FileLink> GetFileAsync(string relativeFileName)
    {
        PathUtils.ArgumentEndsWithName(relativeFileName, nameof(relativeFileName));

        var fullName = FileSystem.CombinePathInternal(FullName, relativeFileName);
        return IsThisDirectory(relativeFileName, fullName)
            ? Task.FromResult(new FileLink(FileSystem, new FileSystem.ExistsAsDifferentFileSystemLinkInfo(fullName, true)))
            : FileSystem.GetFileAsync(fullName);
    }

    /// <summary>
    /// Returns a link to the directory with specified relative full name.
    /// </summary>
    /// <param name="relativeDirectoryName">The path under the <see cref="FileSystemStructureLink.FullName"/>.</param>
    /// <returns>A <see cref="DirectoryLink"/> object representing a link to the directory.</returns>
    public DirectoryLink GetDirectory(string relativeDirectoryName)
    {
        var fullName = FileSystem.CombinePathInternal(FullName, relativeDirectoryName);
        return fullName == FullName
            ? this
            : FileSystem.GetDirectory(fullName);
    }
    /// <summary>
    /// Returns a link to the directory with specified relative full name.
    /// </summary>
    /// <param name="relativeDirectoryName">The path under the <see cref="FileSystemStructureLink.FullName"/>.</param>
    /// <returns>A <see cref="Task"/> of <see cref="DirectoryLink"/> object representing a link to the directory.</returns>
    public Task<DirectoryLink> GetDirectoryAsync(string relativeDirectoryName)
    {
        var fullName = FileSystem.CombinePathInternal(FullName, relativeDirectoryName);
        return fullName == FullName
            ? Task.FromResult(this)
            : FileSystem.GetDirectoryAsync(fullName);
    }

    /// <summary>
    /// Creates all directories and subdirectories in the specified path unless they already exist.
    /// </summary>
    public void Create() => FileSystem.CreateDirectoryInternal(this);
    /// <summary>
    /// Asynchronously creates all directories and subdirectories in the specified path unless they already exist.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task CreateAsync() => FileSystem.CreateDirectoryAsyncInternal(this);
    /// <summary>
    /// Deletes a specified directory, and optionally any subdirectories.
    /// </summary>
    /// <param name="recursive"><see langword="true" /> to remove directories, subdirectories, and files in the path; otherwise, <see langword="false" />.</param>
    public void Delete(bool recursive = false) => FileSystem.DeleteDirectoryInternal(this, recursive);
    /// <summary>
    /// Asynchronously deletes a specified directory, and optionally any subdirectories.
    /// </summary>
    /// <param name="recursive"><see langword="true" /> to remove directories, subdirectories, and files in the path; otherwise, <see langword="false" />.</param>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task DeleteAsync(bool recursive = false) => FileSystem.DeleteDirectoryAsyncInternal(this, recursive);

    /// <summary>
    /// Retrieves a collection of links to files that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to files in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to files in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns>A collection of links to the files.</returns>
    public IList<FileLink> GetFiles(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<FileLink>(this, searchPattern, recursive);
    /// <summary>
    /// Asynchronously retrieves a collection of links to files that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to files in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to files in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a collection of links to the files.</returns>
    public Task<IList<FileLink>> GetFilesAsync(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<FileLink>(this, searchPattern, recursive);
    /// <summary>
    /// Retrieves a collection of links to directories that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to directories in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to directories in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns>A collection of links to the directories.</returns>
    public IList<DirectoryLink> GetDirectories(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<DirectoryLink>(this, searchPattern, recursive);
    /// <summary>
    /// Asynchronously retrieves a collection of links to directories that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to directories in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to directories in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a collection of links to the directories.</returns>
    public Task<IList<DirectoryLink>> GetDirectoriesAsync(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<DirectoryLink>(this, searchPattern, recursive);
    /// <summary>
    /// Retrieves a collection of links to files and directories that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to files and directories in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to files and directories in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns></returns>
    public IList<FileSystemStructureLink> GetLinks(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<FileSystemStructureLink>(this, searchPattern, recursive);
    /// <summary>
    /// Asynchronously retrieves a collection of links to files and subdirectories that match the specified search options.
    /// </summary>
    /// <param name="searchPattern">The search options to match against the links to files and directories in current directory.</param>
    /// <param name="recursive"><see langword="true" /> to get links to files and directories in the current directory and all its subdirectories; otherwise, <see langword="false" />.</param>
    /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains</returns>
    public Task<IList<FileSystemStructureLink>> GetLinksAsync(string? searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<FileSystemStructureLink>(this, searchPattern, recursive);

    /// <summary>
    /// Creates a directory watcher for current link.
    /// </summary>
    /// <param name="recursive"><see langword="true" /> to watch directories, subdirectories, and files in the path; otherwise, <see langword="false" />.</param>
    /// <returns>A <see cref="IFileSystemLinkWatcher"/> object for listening to a directory change notifications and raises events when a directory changes.</returns>
    public IFileSystemLinkWatcher CreateWatcher(bool recursive = false) => FileSystem.CreateDirectoryWatcherInternal(this, recursive);

    private protected override IFileSystemStructureLinkInfo GetInfo() => FileSystem.GetDirectoryInfoInternal(FullName);
    private protected override Task<IFileSystemStructureLinkInfo> GetInfoAsync() => FileSystem.GetDirectoryInfoAsyncInternal(FullName);

    private bool IsThisDirectory(string? relativeName, string fullName) => fullName == FullName && (relativeName == null || !PathUtils.HasRelativeSegment(relativeName));
}
