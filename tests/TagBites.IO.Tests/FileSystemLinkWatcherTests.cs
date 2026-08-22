using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

// Memory has no native watch operations, so these tests cover the fallback watcher.
[Trait("Category", nameof(FileSystemLinkWatcher))]
public class FileSystemLinkWatcherTests() : UnitTestBase(MemoryFileSystem.CreateMemory())
{
    [Fact]
    public void FileWatcher_WriteNewFile_RaisesCreated()
    {
        var file = GetFile();
        using var watcher = file.CreateWatcher();

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        file.WriteAllText("content");

        Assert.NotNull(args);
        Assert.Equal(FileSystemLinkEventType.Create, args.EventType);
        Assert.Equal(file.FullName, args.Link.FullName);
    }

    [Fact]
    public void FileWatcher_OverwriteExistingFile_RaisesChanged()
    {
        var file = GetExistedFile();
        using var watcher = file.CreateWatcher();

        FileSystemLinkChangeEventArgs? createdArgs = null;
        FileSystemLinkChangeEventArgs? changedArgs = null;
        watcher.Created += (_, e) => createdArgs = e;
        watcher.Changed += (_, e) => changedArgs = e;

        file.WriteAllText("new content");

        Assert.Null(createdArgs);
        Assert.NotNull(changedArgs);
        Assert.Equal(FileSystemLinkEventType.Change, changedArgs.EventType);
        Assert.Equal(file.FullName, changedArgs.Link.FullName);
    }

    [Fact]
    public void FileWatcher_DeleteFile_RaisesDeleted()
    {
        var file = GetExistedFile();
        using var watcher = file.CreateWatcher();

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Deleted += (_, e) => args = e;

        file.Delete();

        Assert.NotNull(args);
        Assert.Equal(FileSystemLinkEventType.Delete, args.EventType);
        Assert.Equal(file.FullName, args.Link.FullName);
    }

    [Fact]
    public void FileWatcher_UnrelatedFileChanges_AlsoRaisesEvents()
    {
        // The fallback watcher relays every global event without matching it to the watched link.
        var file = GetFile();
        file.WriteAllText("initial");
        using var watcher = file.CreateWatcher();

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        var otherFile = file.Parent!.GetFile("other.txt");
        otherFile.WriteAllText("other content");

        Assert.NotNull(args);
        Assert.Equal(otherFile.FullName, args.Link.FullName);
    }

    [Fact]
    public void FileWatcher_Disposed_StopsRaisingEvents()
    {
        var file = GetFile();
        var watcher = file.CreateWatcher();

        var raised = false;
        watcher.Created += (_, _) => raised = true;
        watcher.Dispose();

        file.WriteAllText("content");

        Assert.False(raised);
    }

    [Fact]
    public void DirectoryWatcher_NonRecursive_AlsoRaisesForNestedChanges()
    {
        // Same fallback-watcher precision gap as above: depth filtering only works with real per-provider watchers.
        var directory = GetExistedDirectory();
        using var watcher = directory.CreateWatcher();

        var createdNames = new List<string>();
        watcher.Created += (_, e) => createdNames.Add(e.Link.FullName);

        directory.GetFile("direct.txt").WriteAllText("a");

        var nested = directory.GetDirectory("nested");
        nested.Create();
        nested.GetFile("deep.txt").WriteAllText("b");

        Assert.Contains(directory.GetFile("direct.txt").FullName, createdNames);
        Assert.Contains(nested.GetFile("deep.txt").FullName, createdNames);
    }

    [Fact]
    public void DirectoryWatcher_Recursive_RaisesForNestedChanges()
    {
        var directory = GetExistedDirectory();
        var nested = directory.GetDirectory("nested");
        nested.Create();

        using var watcher = directory.CreateWatcher(true);

        var createdNames = new List<string>();
        watcher.Created += (_, e) => createdNames.Add(e.Link.FullName);

        nested.GetFile("deep.txt").WriteAllText("b");

        Assert.Contains(nested.GetFile("deep.txt").FullName, createdNames);
    }

    [Fact]
    public void FileWatcher_MoveWithinSameFileSystem_RaisesMoved()
    {
        var file = GetExistedFile();
        var destination = GetDirectory(1);
        destination.Create();
        var destinationFile = destination.GetFile(file.Name);

        using var watcher = file.CreateWatcher();

        FileSystemLinkMoveEventArgs? args = null;
        watcher.Moved += (_, e) => args = e;

        file.Move(destinationFile);

        Assert.NotNull(args);
        Assert.Equal(file.FullName, args.Link.FullName);
        Assert.Equal(destinationFile.FullName, args.Destination.FullName);
    }

    [Fact]
    public void FileWatcher_MoveIntoWatchedFileSystem_RaisesCreatedWithDestination()
    {
        var source = MemoryFileSystem.CreateMemory();
        var destination = MemoryFileSystem.CreateMemory();
        var sourceFile = source.GetFile("/source.txt");
        sourceFile.WriteAllText("content");
        var destinationFile = destination.GetFile("/destination.txt");

        using var watcher = destinationFile.CreateWatcher();

        var created = new List<FileSystemLinkChangeEventArgs>();
        watcher.Created += (_, e) => created.Add(e);

        sourceFile.Move(destinationFile);

        // A cross-file-system move surfaces as a creation, so the link must be the destination one.
        Assert.NotEmpty(created);
        Assert.All(created, x => Assert.Same(destination, x.Link.FileSystem));
        Assert.All(created, x => Assert.Equal(destinationFile.FullName, x.Link.FullName));
    }

    [Fact]
    public void FileWatcher_MoveOutOfWatchedFileSystem_RaisesDeletedWithSource()
    {
        var source = MemoryFileSystem.CreateMemory();
        var destination = MemoryFileSystem.CreateMemory();
        var sourceFile = source.GetFile("/source.txt");
        sourceFile.WriteAllText("content");
        var destinationFile = destination.GetFile("/destination.txt");

        using var watcher = sourceFile.CreateWatcher();

        var deleted = new List<FileSystemLinkChangeEventArgs>();
        watcher.Deleted += (_, e) => deleted.Add(e);

        sourceFile.Move(destinationFile);

        Assert.NotEmpty(deleted);
        Assert.All(deleted, x => Assert.Same(source, x.Link.FileSystem));
        Assert.All(deleted, x => Assert.Equal(sourceFile.FullName, x.Link.FullName));
    }

    [Fact]
    public void FileWatcher_MoveAcrossFileSystems_RaisesNoMovedEvent()
    {
        var source = MemoryFileSystem.CreateMemory();
        var destination = MemoryFileSystem.CreateMemory();
        var sourceFile = source.GetFile("/source.txt");
        sourceFile.WriteAllText("content");
        var destinationFile = destination.GetFile("/destination.txt");

        using var watcher = destinationFile.CreateWatcher();

        FileSystemLinkMoveEventArgs? args = null;
        watcher.Moved += (_, e) => args = e;

        sourceFile.Move(destinationFile);

        Assert.Null(args);
    }

    [Fact]
    public void RaiseAfterDispose_DoesNotReachHandlers()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var file = fileSystem.GetFile("/a.txt");
        file.WriteAllText("content");

        var watcher = new RelayWatcher(fileSystem.GetDirectory("/"));
        var raised = 0;
        watcher.Created += (_, _) => raised++;
        watcher.Changed += (_, _) => raised++;
        watcher.Deleted += (_, _) => raised++;
        watcher.Moved += (_, _) => raised++;

        watcher.Dispose();

        watcher.RaiseCreated(file);
        watcher.RaiseChanged(file);
        watcher.RaiseDeleted(file);
        watcher.RaiseMoved(file, file);

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Dispose_CalledTwice_ReleasesOnlyOnce()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/"));

        watcher.Dispose();
        watcher.Dispose();

        Assert.True(watcher.IsDisposed);
        Assert.Equal(1, watcher.DisposeCount);
    }

    #region Path filtering

    [Fact]
    public void RaiseByPath_PathEqualToWatchedLink_ReportsTheLinkItself()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var directory = fileSystem.GetDirectory("/watched");
        var watcher = new RelayWatcher(directory);

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        watcher.RaiseCreated("/watched");

        Assert.NotNull(args);
        Assert.Same(directory, args.Link);
    }

    [Fact]
    public void RaiseByPath_WatchedLinkIsFile_IgnoresEveryOtherPath()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetFile("/watched.txt"));

        var raised = 0;
        watcher.Created += (_, _) => raised++;

        watcher.RaiseCreated("/other.txt");

        Assert.Equal(0, raised);
    }

    [Fact]
    public void RaiseByPath_PathOutsideWatchedDirectory_RaisesNothing()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"));

        var raised = 0;
        watcher.Created += (_, _) => raised++;

        watcher.RaiseCreated("/elsewhere/file.txt");

        Assert.Equal(0, raised);
    }

    [Fact]
    public void RaiseByPath_NonRecursive_IgnoresNestedPath()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"));

        var raised = 0;
        watcher.Created += (_, _) => raised++;

        watcher.RaiseCreated("/watched/nested/file.txt");

        Assert.Equal(0, raised);
    }

    [Fact]
    public void RaiseByPath_NonRecursive_AcceptsDirectChild()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"));

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        watcher.RaiseCreated("/watched/file.txt");

        Assert.NotNull(args);
        Assert.Equal("/watched/file.txt", args.Link.FullName);
    }

    [Fact]
    public void RaiseByPath_Recursive_AcceptsNestedPath()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"), true);

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        watcher.RaiseCreated("/watched/nested/file.txt");

        Assert.NotNull(args);
        Assert.Equal("/watched/nested/file.txt", args.Link.FullName);
    }

    [Theory]
    [InlineData("/watched/sub/", FileSystemLinkType.Directory)]
    [InlineData("/watched/sub", FileSystemLinkType.Directory)]
    [InlineData("/watched/file.txt", FileSystemLinkType.File)]
    public void RaiseByPath_UnknownPath_TypeFollowsTheTrailingSeparatorAndExtension(string path, FileSystemLinkType expected)
    {
        // Nothing exists under that path, so the type is guessed: a trailing separator or a missing extension means a directory.
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"), true);

        FileSystemLinkChangeEventArgs? args = null;
        watcher.Created += (_, e) => args = e;

        watcher.RaiseCreated(path);

        Assert.NotNull(args);
        Assert.Equal(expected, ((FileSystemStructureLink)args.Link).Type);
    }

    [Fact]
    public void RaiseMovedByPath_PathOutsideWatchedDirectory_StillReported()
    {
        // A move is not filtered to the watched subtree, because either side may lie outside it.
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"));

        FileSystemLinkMoveEventArgs? args = null;
        watcher.Moved += (_, e) => args = e;

        watcher.RaiseMoved("/elsewhere/a.txt", "/other/b.txt");

        Assert.NotNull(args);
        Assert.Equal("/elsewhere/a.txt", args.Link.FullName);
        Assert.Equal("/other/b.txt", args.Destination.FullName);
    }

    [Fact]
    public void RaiseByPath_NoHandler_DoesNotResolveTheLink()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/watched"));

        watcher.RaiseCreated("/watched/file.txt");
        watcher.RaiseChanged("/watched/file.txt");
        watcher.RaiseDeleted("/watched/file.txt");
        watcher.RaiseMoved("/watched/a.txt", "/watched/b.txt");
    }

    #endregion

    private sealed class RelayWatcher(IFileSystemLink link, bool recursive = false) : FileSystemLinkWatcher(link, recursive)
    {
        public int DisposeCount { get; private set; }


        public void RaiseCreated(IFileSystemLink link) => OnCreated(link);
        public void RaiseChanged(IFileSystemLink link) => OnChanged(link);
        public void RaiseDeleted(IFileSystemLink link) => OnDeleted(link);
        public void RaiseMoved(IFileSystemLink source, IFileSystemLink destination) => OnMoved(source, destination);

        public void RaiseCreated(string fullName) => OnCreated(fullName);
        public void RaiseChanged(string fullName) => OnChanged(fullName);
        public void RaiseDeleted(string fullName) => OnDeleted(fullName);
        public void RaiseMoved(string source, string destination) => OnMoved(source, destination);

        protected override void Dispose(bool disposing) => DisposeCount++;
    }
}
