using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemLinkSynchronizer))]
public class FileSystemLinkSynchronizerTests() : UnitTestBase(MemoryFileSystem.CreateMemory())
{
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
        // Sync runs on a background task, so WaitForSync can return before the copy has happened.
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
        // The watcher queues Pending on a background task, so WaitForSync can return before to write.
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

    #region Enabled

    [Fact]
    public void Enabled_SetToTheCurrentValue_IsIgnored()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        synchronizer.Enabled = false;
        Assert.False(synchronizer.Enabled);

        synchronizer.Enabled = true;
        synchronizer.Enabled = true;

        Assert.True(synchronizer.Enabled);
    }

    [Fact]
    public async Task Add_WhileEnabled_StartsSynchronizingTheNewPairAsync()
    {
        using var synchronizer = new FileSystemLinkSynchronizer { Enabled = true };
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetDirectory(1);

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        await WaitUntil(() => destination.GetFile("a.txt").Exists);

        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
    }

    [Fact]
    public async Task Remove_WhileEnabled_StopsPropagatingChangesAsync()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        synchronizer.WaitForSync(5000);

        Assert.True(synchronizer.Remove(source, destination));

        source.GetFile("after-remove.txt").WriteAllText("content");
        await Task.Delay(200);

        Assert.False(destination.GetFile("after-remove.txt").Exists);
    }

    [Fact]
    public void Add_BothWaysMode_ReleasesWatchersOnBothSides()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetExistedDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.BothWaysUsingLastWriteTime);
        synchronizer.Enabled = true;

        Assert.True(synchronizer.Remove(source, destination));

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.BothWaysUsingLastWriteTime);

        Assert.True(synchronizer.Remove(source, destination));
    }

    #endregion

    #region Failing watcher

    [Fact]
    public void Enabled_SourceCannotBeWatched_ThrowsAndLeavesTheSynchronizerDisabled()
    {
        var fileSystem = WatchFailingFileSystemOperations.CreateFileSystem(out var operations);
        var watchable = fileSystem.GetDirectory("/watchable");
        watchable.Create();
        var unwatchable = fileSystem.GetDirectory("/unwatchable");
        unwatchable.Create();
        operations.WatchDenied.Add(unwatchable.FullName);

        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(watchable, fileSystem.GetDirectory("/first-copy"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(unwatchable, fileSystem.GetDirectory("/second-copy"), FileSystemSynchronizeMode.OneWay);

        var exception = Assert.Throws<AggregateException>(() => synchronizer.Enabled = true);

        Assert.Contains(exception.InnerExceptions, x => x is IOException);
        Assert.False(synchronizer.Enabled);
    }

    [Fact]
    public void Dispose_AfterFailedStart_ReleasesTheWatchersLeftBehind()
    {
        var fileSystem = WatchFailingFileSystemOperations.CreateFileSystem(out var operations);
        var watchable = fileSystem.GetDirectory("/watchable");
        watchable.Create();
        var unwatchable = fileSystem.GetDirectory("/unwatchable");
        unwatchable.Create();
        operations.WatchDenied.Add(unwatchable.FullName);

        var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(watchable, fileSystem.GetDirectory("/first-copy"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(unwatchable, fileSystem.GetDirectory("/second-copy"), FileSystemSynchronizeMode.OneWay);
        Assert.Throws<AggregateException>(() => synchronizer.Enabled = true);

        synchronizer.Dispose();

        Assert.False(synchronizer.Remove(watchable, fileSystem.GetDirectory("/first-copy")));
    }

    #endregion

    #region WaitForSync

    [Fact]
    public void WaitForSync_NoPairs_ReturnsImmediately()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();

        synchronizer.WaitForSync();

        Assert.Null(synchronizer.Synchronized);
    }

    [Fact]
    public void WaitForSync_Timeout_WaitsForThePendingSynchronization()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        synchronizer.WaitForSync(TimeSpan.FromSeconds(5));

        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
    }

    [Fact]
    public void WaitForSync_AlreadySynchronized_ReturnsImmediately()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = GetExistedDirectory();
        var destination = GetDirectory(1);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        synchronizer.WaitForSync(5000);

        synchronizer.WaitForSync();

        Assert.True(synchronizer.Synchronized);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData((long)int.MaxValue + 1)]
    public void WaitForSync_TimeoutOutOfRange_ThrowsArgumentOutOfRangeException(long milliseconds)
    {
        using var synchronizer = new FileSystemLinkSynchronizer();

        Assert.Throws<ArgumentOutOfRangeException>(() => synchronizer.WaitForSync(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public async Task ForceSyncAsync_NoPairs_CompletesImmediatelyAsync()
    {
        using var synchronizer = new FileSystemLinkSynchronizer();

        await synchronizer.ForceSyncAsync();

        Assert.Null(synchronizer.Synchronized);
    }

    #endregion

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < deadline)
            await Task.Delay(50);
    }

    private sealed class FinalizerProbe : FileSystemLinkSynchronizer
    {
        public void DisposeAsFinalizerWould() => Dispose(false);
    }
}
