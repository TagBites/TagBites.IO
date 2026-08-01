using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

// Memory has no native watch operations, so these tests cover the fallback watcher, which only relays events raised by this same FileSystem instance.
[Trait("Category", nameof(FileSystemLinkWatcher))]
public class FileSystemLinkWatcherTests : UnitTestBase
{
    public FileSystemLinkWatcherTests() : base(FileSystem.CreateMemory()) { }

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
        // The fallback watcher relays the global Created event without checking it belongs to the watched link, so unrelated files are reported too - a precision gap, not the intended contract.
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
        var source = FileSystem.CreateMemory();
        var destination = FileSystem.CreateMemory();
        var sourceFile = source.GetFile("/source.txt");
        sourceFile.WriteAllText("content");
        var destinationFile = destination.GetFile("/destination.txt");

        using var watcher = destinationFile.CreateWatcher();

        var created = new List<FileSystemLinkChangeEventArgs>();
        watcher.Created += (_, e) => created.Add(e);

        sourceFile.Move(destinationFile);

        // A move across file systems reports a creation on the destination side, so every event has to describe the destination link, never the foreign source one.
        Assert.NotEmpty(created);
        Assert.All(created, x => Assert.Same(destination, x.Link.FileSystem));
        Assert.All(created, x => Assert.Equal(destinationFile.FullName, x.Link.FullName));
    }

    [Fact]
    public void FileWatcher_MoveOutOfWatchedFileSystem_RaisesDeletedWithSource()
    {
        var source = FileSystem.CreateMemory();
        var destination = FileSystem.CreateMemory();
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
        var source = FileSystem.CreateMemory();
        var destination = FileSystem.CreateMemory();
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
        var fileSystem = FileSystem.CreateMemory();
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
        var fileSystem = FileSystem.CreateMemory();
        var watcher = new RelayWatcher(fileSystem.GetDirectory("/"));

        watcher.Dispose();
        watcher.Dispose();

        Assert.True(watcher.IsDisposed);
        Assert.Equal(1, watcher.DisposeCount);
    }

    private sealed class RelayWatcher : FileSystemLinkWatcher
    {
        public int DisposeCount { get; private set; }

        public RelayWatcher(IFileSystemLink link)
            : base(link, false)
        { }


        public void RaiseCreated(IFileSystemLink link) => OnCreated(link);
        public void RaiseChanged(IFileSystemLink link) => OnChanged(link);
        public void RaiseDeleted(IFileSystemLink link) => OnDeleted(link);
        public void RaiseMoved(IFileSystemLink source, IFileSystemLink destination) => OnMoved(source, destination);

        protected override void Dispose(bool disposing) => DisposeCount++;
    }
}
