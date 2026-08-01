using System.IO;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemLinkSynchronizer))]
public class FileSystemLinkSynchronizerTests : UnitTestBase
{
    public FileSystemLinkSynchronizerTests() : base(FileSystem.CreateMemory()) { }

    [Fact]
    public void Add_SamePairTwice_ThrowsException()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        Assert.ThrowsAny<Exception>(() => synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay));
    }

    [Fact]
    public void Remove_RegisteredPair_ReturnsTrue()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        var result = synchronizer.Remove(source, destination);

        Assert.True(result);
    }

    [Fact]
    public void Remove_NotRegisteredPair_ReturnsFalse()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);

        var result = synchronizer.Remove(source, destination);

        Assert.False(result);
    }

    [Fact]
    public void Enabled_Default_IsFalseAndSynchronizedIsNull()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();

        Assert.False(synchronizer.Enabled);
        Assert.Null(synchronizer.Synchronized);
    }

    [Fact]
    public async Task ForceSyncAsync_DestinationWithoutWriteAccess_RaisesSyncFailed()
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/source/a.txt").WriteAllText("a");

        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = fileSystem.GetDirectory("/source");
        var destination = fileSystem.GetDirectory("/destination");
        operations.WriteDenied.Add("/destination");

        FileSystemLinkSyncFailedEventArgs? failure = null;
        synchronizer.SyncFailed += (_, e) => failure ??= e;

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        Assert.NotNull(failure);
        Assert.Same(source, failure!.Source);
        Assert.Same(destination, failure.Destination);
        Assert.IsAssignableFrom<IOException>(failure.Exception);
        Assert.Equal(1, failure.Attempt);
        Assert.True(failure.WillRetry);
    }

    [Fact]
    public async Task ForceSyncAsync_HandlerThrows_DoesNotStopTheSynchronizer()
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/source/a.txt").WriteAllText("a");

        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = fileSystem.GetDirectory("/source");
        var destination = fileSystem.GetDirectory("/destination");
        operations.WriteDenied.Add("/destination");

        var raised = 0;
        synchronizer.SyncFailed += (_, _) =>
        {
            raised++;
            throw new InvalidOperationException("from the handler");
        };

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        Assert.True(raised > 0);
    }

    [Fact]
    public async Task ForceSyncAsync_OneWayPair_CopiesExistingContentToDestination()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetDirectory(1);

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        Assert.True(destination.Exists);
        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
    }

    [Fact]
    public async Task Enabled_TogglingOn_SynchronizesExistingPairsImmediately()
    {
        // WaitForSync() alone was occasionally flaky under parallel test execution (background Task.Run scheduling delays) - poll instead, same as Enabled_WatcherDrivenChange_PropagatesToDestination.
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        synchronizer.Enabled = true;

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!destination.GetFile("a.txt").Exists && DateTime.UtcNow < deadline)
            await Task.Delay(50);

        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
    }

    [Fact]
    public async Task Enabled_WatcherDrivenChange_PropagatesToDestination()
    {
        // The watcher queues Pending() on a background task, so WaitForSync() alone can return before the write is even queued - poll instead.
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await synchronizer.ForceSyncAsync();

        source.GetFile("new.txt").WriteAllText("content");

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!destination.GetFile("new.txt").Exists && DateTime.UtcNow < deadline)
            await Task.Delay(50);

        Assert.Equal("content", destination.GetFile("new.txt").ReadAllText());
    }

    [Fact]
    public void Enabled_SetFalse_StopsPropagatingChanges()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        synchronizer.WaitForSync(5000);

        synchronizer.Enabled = false;
        source.GetFile("after-disable.txt").WriteAllText("content");

        Assert.False(destination.GetFile("after-disable.txt").Exists);
    }

    [Fact]
    public void DisposeFromFinalizer_LeavesManagedStateAlone()
    {
        var synchronizer = new FinalizerProbe();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        synchronizer.DisposeAsFinalizerWould();

        Assert.True(synchronizer.Remove(source, destination));
    }

    private sealed class FinalizerProbe : FileSystemLinkSynchronizer
    {
        public void DisposeAsFinalizerWould() => Dispose(false);
    }
}
