using System.Collections.Concurrent;
using System.Diagnostics;
using TagBites.IO.Operations;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using TagBites.Utils;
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

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SyncFailed_HandlerWaitsForANewSynchronization_CompletesAsync(bool usesWaitForSync, bool removesThePair)
    {
        const int timeout = 5000;
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/source/a.txt").WriteAllText("a");
        operations.WriteDenied.Add("/destination");
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = fileSystem.GetDirectory("/source");
        var destination = fileSystem.GetDirectory("/destination");
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        var waitTime = TimeSpan.Zero;
        var isCopied = false;
        synchronizer.SyncFailed += (_, _) =>
        {
            operations.WriteDenied.Clear();
            if (removesThePair)
                synchronizer.Remove(source, destination);

            var stopwatch = Stopwatch.StartNew();
            if (usesWaitForSync)
                synchronizer.WaitForSync(timeout);
            else
                synchronizer.ForceSyncAsync().Wait(timeout);
            waitTime = stopwatch.Elapsed;
            isCopied = fileSystem.GetFile("/destination/a.txt").Exists;
        };

        await synchronizer.ForceSyncAsync();

        Assert.Equal(!removesThePair, isCopied);
        Assert.InRange(waitTime.TotalMilliseconds, 0, timeout - 1000);
    }

    [Fact]
    public async Task SyncFailed_HandlerAwaitsANewSynchronization_CompletesAfterTheCopyAsync()
    {
        for (var i = 0; i < 5; i++)
        {
            var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
            var destination = new FileSystem(operations).GetDirectory("/destination");
            var source = GetExistedDirectory();
            source.GetFile("a.txt").WriteAllText("a");
            using var synchronizer = new FileSystemLinkSynchronizer();
            synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
            var isCopied = new TaskCompletionSource<bool>();
            synchronizer.SyncFailed += async (_, _) =>
            {
                operations.IsWriteDenied = false;
                await synchronizer.ForceSyncAsync();
                isCopied.TrySetResult(destination.GetFile("a.txt").Exists);
            };

            await synchronizer.ForceSyncAsync();

            Assert.True(await isCopied.Task);
        }
    }

    [Fact]
    public async Task SyncFailed_SlowHandler_StartsNoRetryBeforeItReturnsAsync()
    {
        var writes = 0;
        var writesBeforeTheReturn = 0;
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true, WriteStarting = () => Interlocked.Increment(ref writes) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        synchronizer.SyncFailed += (_, e) =>
        {
            if (e.Attempt > 1)
                return;

            Thread.Sleep(1300);
            writesBeforeTheReturn = writes;
        };

        await synchronizer.ForceSyncAsync();
        await WaitUntil(() => writes > 1);

        Assert.Equal(1, writesBeforeTheReturn);
        Assert.True(writes > 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForSync_PairRemovedDuringTheCopy_WaitsForTheCopyAsync(bool disposes)
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { WriteStarting = () => Thread.Sleep(300) };
        var destination = new FileSystem(operations).GetDirectory("/destination");
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => operations.MaxParallelWrites > 0);

        if (disposes)
            synchronizer.Dispose();
        else
            synchronizer.Remove(source, destination);
        synchronizer.WaitForSync(5000);

        Assert.True(destination.GetFile("a.txt").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForSync_PairRemovedDuringTheCopyAfterAFailure_WaitsForTheCopyAsync(bool disposes)
    {
        using var release = new ManualResetEventSlim();
        var isWriting = false;
        DirectoryLink? destination = null;
        var memory = MemoryFileSystem.CreateMemory();
        var operations = new SlowWriteOperations(memory) { IsWriteDenied = true };
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = AddPair(synchronizer, operations);
        synchronizer.SyncFailed += (_, e) => destination = (DirectoryLink)e.Destination;
        await synchronizer.ForceSyncAsync();
        operations.IsWriteDenied = false;
        operations.WriteStarting = () =>
        {
            isWriting = true;
            release.Wait(5000);
        };
        var waiting = Task.Run(synchronizer.WaitForSync);
        await Task.Delay(100);
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => isWriting);

        if (disposes)
            synchronizer.Dispose();
        else
            synchronizer.Remove(source, destination!);
        _ = Task.Delay(100).ContinueWith(_ => release.Set());
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(memory.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public void WaitForSync_RunningSynchronization_StartsNoNewOne()
    {
        var writes = 0;
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { WriteStarting = () => CountSlowWrite(ref writes) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        synchronizer.Enabled = true;

        for (var i = 0; i < 10; i++)
            synchronizer.WaitForSync(20);
        synchronizer.WaitForSync(5000);

        Assert.True(synchronizer.Synchronized);
        Assert.Equal(1, writes);
    }

    [Fact]
    public void WaitForSync_AnotherPairStillRuns_StartsNoFinishedPairAgain()
    {
        var fastWrites = 0;
        var slowWrites = 0;
        var fastOperations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { WriteStarting = () => Interlocked.Increment(ref fastWrites) };
        var slowOperations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { WriteStarting = () => CountSlowWrite(ref slowWrites) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, fastOperations);
        AddPair(synchronizer, slowOperations);
        synchronizer.Enabled = true;

        for (var i = 0; i < 10; i++)
            synchronizer.WaitForSync(20);
        synchronizer.WaitForSync(5000);

        Assert.True(synchronizer.Synchronized);
        Assert.Equal((1, 1), (fastWrites, slowWrites));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForSync_ChangeDuringTheCopy_WaitsForTheNewContentAsync(bool enabled)
    {
        using var release = new ManualResetEventSlim();
        var memory = MemoryFileSystem.CreateMemory();
        var operations = new SlowWriteOperations(memory) { WriteStarting = () => release.Wait(5000) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = AddPair(synchronizer, operations);
        if (enabled)
            synchronizer.Enabled = true;
        else
            _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => operations.MaxParallelWrites > 0);

        source.GetFile("a.txt").WriteAllText("b");
        // The change is queued on another thread
        await Task.Delay(300);
        _ = Task.Delay(100).ContinueWith(_ => release.Set());
        synchronizer.WaitForSync(5000);

        Assert.Equal("b", memory.GetFile("/destination/a.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Enabled_AnotherPairStillRuns_PropagatesTheChangeAsync(bool forcesSync)
    {
        using var release = new ManualResetEventSlim();
        var slowOperations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var memory = MemoryFileSystem.CreateMemory();
        using var synchronizer = new FileSystemLinkSynchronizer();
        var slowSource = AddPair(synchronizer, slowOperations);
        var source = AddPair(synchronizer, new SlowWriteOperations(memory));
        if (forcesSync)
        {
            synchronizer.Enabled = true;
            synchronizer.WaitForSync(5000);
        }

        var hasStarted = false;
        slowOperations.WriteStarting = () =>
        {
            hasStarted = true;
            release.Wait(20000);
        };
        if (forcesSync)
            slowSource.GetFile("b.txt").WriteAllText("b");
        else
            synchronizer.Enabled = true;
        await WaitUntil(() => hasStarted);
        if (forcesSync)
            _ = synchronizer.ForceSyncAsync();

        source.GetFile("b.txt").WriteAllText("b");
        await WaitUntil(() => memory.GetFile("/destination/b.txt").Exists);
        var isPropagated = memory.GetFile("/destination/b.txt").Exists;
        release.Set();

        Assert.True(isPropagated);
    }

    [Fact]
    public async Task Enabled_TwoPairsWaitForTheSamePair_RunIndependentlyAsync()
    {
        using var release = new ManualResetEventSlim();
        using var slowRelease = new ManualResetEventSlim();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        fileSystem.GetFile("/destination/2025/summary.txt").WriteAllText("summary");
        fileSystem.GetFile("/destination/2026/summary.txt").WriteAllText("summary");
        var slowOperations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var memory = MemoryFileSystem.CreateMemory();
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/source");
        source.Create();
        synchronizer.Add(source, fileSystem.GetDirectory("/destination"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/destination/2025"), new FileSystem(slowOperations).GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/destination/2026"), memory.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        synchronizer.WaitForSync(5000);
        slowOperations.WriteStarting = () => slowRelease.Wait(20000);
        var hasStarted = false;
        operations.WriteStarting = () =>
        {
            hasStarted = true;
            release.Wait(20000);
        };
        source.GetFile("a.txt").WriteAllText("a");
        await WaitUntil(() => hasStarted);

        operations.WriteStarting = null;
        fileSystem.GetFile("/destination/2025/notes.txt").WriteAllText("notes");
        // The change is queued on another thread
        await Task.Delay(300);
        fileSystem.GetFile("/destination/2026/notes.txt").WriteAllText("notes");
        await Task.Delay(300);
        release.Set();
        await WaitUntil(() => memory.GetFile("/archive/notes.txt").Exists);
        var isPropagated = memory.GetFile("/archive/notes.txt").Exists;
        slowRelease.Set();

        Assert.True(isPropagated);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForSync_DuringForceSync_KeepsTheOrderOfChainedPairsAsync(bool changesDuringTheCopy)
    {
        using var release = new ManualResetEventSlim();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        fileSystem.GetFile("/drafts/summary.txt").WriteAllText("summary");
        fileSystem.GetFile("/reports/summary.txt").WriteAllText("outdated");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(fileSystem.GetDirectory("/drafts"), fileSystem.GetDirectory("/reports"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/reports"), fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        var hasStarted = false;
        operations.WriteStarting = () =>
        {
            hasStarted = true;
            release.Wait(5000);
        };
        var requests = new List<Task> { synchronizer.ForceSyncAsync() };
        await WaitUntil(() => hasStarted);

        operations.WriteStarting = null;
        if (changesDuringTheCopy)
        {
            fileSystem.GetFile("/drafts/summary.txt").WriteAllText("final summary");
            requests.Add(synchronizer.ForceSyncAsync());
        }
        synchronizer.WaitForSync(300);
        release.Set();
        await Task.WhenAll(requests).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(changesDuringTheCopy ? "final summary" : "summary", fileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(nameof(FileSystemLinkSynchronizer.Remove))]
    [InlineData(nameof(FileSystemLinkSynchronizer.Dispose))]
    [InlineData(nameof(FileSystemLinkSynchronizer.ForceSyncAsync))]
    public async Task WaitForSync_FirstPairOfAChainFailed_KeepsTheOrderOfChainedPairsAsync(string? methodDuringThePause)
    {
        var writes = 0;
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        var drafts = fileSystem.GetDirectory("/drafts");
        var reports = fileSystem.GetDirectory("/reports");
        drafts.GetFile("summary.txt").WriteAllText("final summary");
        reports.GetFile("summary.txt").WriteAllText("outdated");
        operations.WriteStarting = () =>
        {
            if (Interlocked.Increment(ref writes) == 1)
                throw new IOException("The write is denied.");
        };
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(drafts, reports, FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(reports, fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        var waiting = Task.Run(synchronizer.WaitForSync);
        await Task.Delay(100);
        if (methodDuringThePause == nameof(synchronizer.Remove))
            synchronizer.Remove(drafts, reports);
        else if (methodDuringThePause == nameof(synchronizer.Dispose))
            synchronizer.Dispose();
        else if (methodDuringThePause == nameof(synchronizer.ForceSyncAsync))
            _ = synchronizer.ForceSyncAsync();
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));

        var isCanceled = methodDuringThePause is nameof(synchronizer.Remove) or nameof(synchronizer.Dispose);
        Assert.Equal(isCanceled ? "outdated" : "final summary", fileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Fact]
    public async Task WaitForSync_DuringAFailingRetryOfAChain_KeepsTheOrderOfChainedPairsAsync()
    {
        using var release = new ManualResetEventSlim();
        var isRetrying = false;
        var writes = 0;
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        fileSystem.GetFile("/drafts/summary.txt").WriteAllText("final summary");
        fileSystem.GetFile("/reports/summary.txt").WriteAllText("outdated");
        operations.WriteStarting = () =>
        {
            var write = Interlocked.Increment(ref writes);
            if (write == 3)
            {
                isRetrying = true;
                release.Wait(5000);
            }
            if (write is 1 or 3)
                throw new IOException("The write is denied.");
        };
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(fileSystem.GetDirectory("/drafts"), fileSystem.GetDirectory("/reports"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/reports"), fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();
        await WaitUntil(() => isRetrying);

        var waiting = Task.Run(synchronizer.WaitForSync);
        await Task.Delay(100);
        release.Set();
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("final summary", fileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Fact]
    public async Task WaitForSync_FirstPairOfABranchedChainFailed_KeepsTheOrderOfRegistrationAsync()
    {
        var writes = 0;
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        fileSystem.GetFile("/drafts/summary.txt").WriteAllText("final summary");
        foreach (var directory in new[] { "/reports/new", "/review", "/reports/approved" })
            fileSystem.GetFile(directory + "/summary.txt").WriteAllText("outdated");
        operations.WriteStarting = () =>
        {
            if (Interlocked.Increment(ref writes) == 1)
                throw new IOException("The write is denied.");
        };
        using var synchronizer = new FileSystemLinkSynchronizer();
        foreach (var (source, destination) in new[] { ("/drafts", "/reports/new"), ("/reports/new", "/review"), ("/review", "/reports/approved"), ("/reports", "/archive") })
            synchronizer.Add(fileSystem.GetDirectory(source), fileSystem.GetDirectory(destination), FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        synchronizer.WaitForSync(10000);

        Assert.Equal("final summary", fileSystem.GetFile("/archive/approved/summary.txt").ReadAllText());
    }

    [Fact]
    public async Task WaitForSync_ChainedPairsFail_CountsTheAttemptsOfEachPairAsync()
    {
        var attempts = new ConcurrentQueue<(string Destination, int Number)>();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var fileSystem = new FileSystem(operations);
        fileSystem.GetFile("/drafts/summary.txt").WriteAllText("final summary");
        fileSystem.GetFile("/reports/summary.txt").WriteAllText("outdated");
        operations.IsWriteDenied = true;
        // The retry of the second pair has to start during the pass of the first one.
        operations.WriteStarting = () => Thread.Sleep(attempts.Count < 2 ? 0 : 400);
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.SyncFailed += (_, e) => attempts.Enqueue((e.Destination.FullName, e.Attempt));
        synchronizer.Add(fileSystem.GetDirectory("/drafts"), fileSystem.GetDirectory("/reports"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/reports"), fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        for (var i = 0; i < 3; i++)
            synchronizer.WaitForSync(5000);

        foreach (var pair in attempts.GroupBy(x => x.Destination))
            Assert.Equal(Enumerable.Range(1, pair.Count()), pair.Select(x => x.Number));
        Assert.Equal(2, attempts.Count(x => x.Number == 3));
    }

    [Fact]
    public async Task WaitForSync_ChangeDuringTheCopyAfterAFailure_WaitsForTheNewContentAsync()
    {
        using var release = new ManualResetEventSlim();
        var isWriting = false;
        var memory = MemoryFileSystem.CreateMemory();
        var operations = new SlowWriteOperations(memory) { IsWriteDenied = true };
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = AddPair(synchronizer, operations);
        await synchronizer.ForceSyncAsync();
        operations.IsWriteDenied = false;
        operations.WriteStarting = () =>
        {
            isWriting = true;
            release.Wait(5000);
        };
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => isWriting);

        source.GetFile("a.txt").WriteAllText("b");
        _ = Task.Delay(100).ContinueWith(_ => release.Set());
        synchronizer.WaitForSync(5000);

        Assert.Equal("b", memory.GetFile("/destination/a.txt").ReadAllText());
    }

    [Fact]
    public void WaitForSync_FailedPairRepaired_WaitsForTheRetryAndKeepsOtherPairs()
    {
        var writes = 0;
        var failures = 0;
        var brokenOperations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { WriteStarting = () => Interlocked.Increment(ref writes) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.SyncFailed += (_, _) => Interlocked.Increment(ref failures);
        AddPair(synchronizer, brokenOperations);
        AddPair(synchronizer, operations);
        synchronizer.Enabled = true;
        for (var i = 0; i < 2; i++)
            synchronizer.WaitForSync(5000);
        var failuresBeforeTheRepair = failures;

        brokenOperations.IsWriteDenied = false;
        synchronizer.WaitForSync(5000);

        Assert.True(synchronizer.Synchronized);
        Assert.True(failuresBeforeTheRepair > 0);
        Assert.Equal((1, failuresBeforeTheRepair), (writes, failures));
    }

    [Fact]
    public async Task SyncFailed_PairRemovedDuringTheCopy_ReportsNoRetryAsync()
    {
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { IsWriteDenied = true };
        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = AddPair(synchronizer, operations);
        var failures = new List<FileSystemLinkSyncFailedEventArgs>();
        synchronizer.SyncFailed += (_, e) => failures.Add(e);
        await synchronizer.ForceSyncAsync();
        operations.WriteStarting = () => synchronizer.Remove(source, (DirectoryLink)failures[0].Destination);

        await synchronizer.ForceSyncAsync();

        Assert.Equal([true, false], failures.Select(x => x.WillRetry));
    }

    [Fact]
    public async Task Add_PairRemovedDuringTheCopy_RunsOneCopyAtATimeAsync()
    {
        var writes = 0;
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { WriteStarting = () => CountSlowWrite(ref writes) };
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/source");
        source.GetFile("a.txt").WriteAllText("a");
        var destination = new FileSystem(operations).GetDirectory("/destination");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => writes > 0);

        synchronizer.Remove(source, destination);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        await synchronizer.ForceSyncAsync();

        Assert.Equal((2, 1), (writes, operations.MaxParallelWrites));
    }

    [Fact]
    public async Task Remove_FailedPair_SynchronizedIsTrueWithoutTheRetryAsync()
    {
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations())) { IsWriteDenied = true };
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/source");
        source.GetFile("a.txt").WriteAllText("a");
        var destination = new FileSystem(operations).GetDirectory("/destination");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        for (var i = 0; i < 4; i++)
            await synchronizer.ForceSyncAsync();
        var synchronizedBefore = synchronizer.Synchronized;

        synchronizer.Remove(source, destination);
        await Task.Delay(100);

        Assert.Equal((false, true), (synchronizedBefore, synchronizer.Synchronized));
    }

    [Fact]
    public async Task SyncFailed_EveryAttempt_PausesGrowFromOneToFiveSecondsAsync()
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
        using var synchronizer = new FastRetrySynchronizer();
        AddPair(synchronizer, operations);

        await EnableUntilAbandonedAsync(synchronizer);

        Assert.Equal([1000, 1000, 1500, 2000, 2500, 3000, 3500, 4000, 4500, 5000], synchronizer.SkippedPauses);
    }

    [Fact]
    public async Task Remove_AbandonedPair_SynchronizedIsTrueAsync()
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
        using var synchronizer = new FastRetrySynchronizer();
        var source = AddPair(synchronizer, operations);
        var failure = await EnableUntilAbandonedAsync(synchronizer);
        var synchronizedBefore = synchronizer.Synchronized;

        synchronizer.Remove(source, (DirectoryLink)failure.Destination);
        await WaitUntil(() => synchronizer.Synchronized == true);

        Assert.Equal((false, true), (synchronizedBefore, synchronizer.Synchronized));
    }

    [Fact]
    public async Task Remove_DuringACopyThatFails_SynchronizedIsTrueAsync()
    {
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/source");
        source.GetFile("a.txt").WriteAllText("a");
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
        var destination = new FileSystem(operations).GetDirectory("/destination");
        using var synchronizer = new FileSystemLinkSynchronizer();
        operations.WriteStarting = () => synchronizer.Remove(source, destination);
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);

        synchronizer.Enabled = true;
        await WaitUntil(() => synchronizer.Synchronized == true);

        Assert.True(synchronizer.Synchronized);
    }

    [Fact]
    public async Task Synchronized_AbandonedPair_IsFalseUntilThePairIsRepairedAsync()
    {
        var brokenMemory = MemoryFileSystem.CreateMemory();
        var brokenOperations = new SlowWriteOperations(brokenMemory) { IsWriteDenied = true };
        var memory = MemoryFileSystem.CreateMemory();
        using var synchronizer = new FastRetrySynchronizer();
        AddPair(synchronizer, brokenOperations);
        var source = AddPair(synchronizer, new SlowWriteOperations(memory));
        await EnableUntilAbandonedAsync(synchronizer);

        source.GetFile("b.txt").WriteAllText("b");
        await WaitUntil(() => memory.GetFile("/destination/b.txt").Exists);
        await Task.Delay(100);
        var synchronizedBefore = synchronizer.Synchronized;
        brokenOperations.IsWriteDenied = false;
        synchronizer.WaitForSync(5000);

        Assert.Equal((false, true), (synchronizedBefore, synchronizer.Synchronized));
        Assert.True(brokenMemory.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public async Task ForceSyncAsync_ManyRequestsDuringTheCopy_RunOneMorePassAsync()
    {
        using var release = new ManualResetEventSlim();
        var writes = 0;
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations()));
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        // The next thread starts with this slow pair, so the requests for the first pair meet in the queue.
        AddPair(synchronizer, new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { WriteStarting = () => Thread.Sleep(20) });
        operations.WriteStarting = () =>
        {
            if (Interlocked.Increment(ref writes) == 1)
                release.Wait(30000);
        };
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => writes > 0, 30000);

        var requests = Task.WhenAll(Enumerable.Range(0, 20).Select(_ => synchronizer.ForceSyncAsync()));
        await Task.Delay(100);
        var lateRequest = synchronizer.ForceSyncAsync();
        release.Set();
        await Task.WhenAll(requests, lateRequest);

        Assert.Equal(2, writes);
    }

    [Fact]
    public async Task ForceSyncAsync_Completed_ReportsTheSynchronizedStateAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, GetDirectory(1), FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;

        for (var i = 0; i < 200; i++)
        {
            await synchronizer.ForceSyncAsync();

            Assert.True(synchronizer.Synchronized);
        }
    }

    [Fact]
    public async Task ForceSyncAsync_DisabledWhileAnotherPassRuns_CompletesAfterTheCopyAsync()
    {
        using var release = new ManualResetEventSlim();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { WriteStarting = () => release.Wait(5000) };
        var destination = new FileSystem(operations).GetDirectory("/destination");
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitUntil(() => operations.MaxParallelWrites > 0);
        source.GetFile("b.txt").WriteAllText("b");
        await Task.Delay(300);

        var synchronization = synchronizer.ForceSyncAsync();
        synchronizer.Enabled = false;
        release.Set();
        await synchronization;

        Assert.True(destination.GetFile("b.txt").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Remove_FailedPair_CancelsTheRetryAsync(bool duringTheDelay)
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/source/a.txt").WriteAllText("a");

        using var synchronizer = new FileSystemLinkSynchronizer();
        var source = fileSystem.GetDirectory("/source");
        var destination = fileSystem.GetDirectory("/destination");
        operations.WriteDenied.Add("/destination");
        var failed = new TaskCompletionSource();
        synchronizer.SyncFailed += (_, _) =>
        {
            if (!duringTheDelay)
                synchronizer.Remove(source, destination);
            failed.TrySetResult();
        };

        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        _ = synchronizer.ForceSyncAsync();
        await failed.Task;
        await Task.Delay(300);
        if (duringTheDelay)
            Assert.True(synchronizer.Remove(source, destination));
        operations.WriteDenied.Clear();
        await Task.Delay(1500);

        Assert.False(fileSystem.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public async Task Dispose_FailedPair_CancelsTheRetryAsync()
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/source/a.txt").WriteAllText("a");
        operations.WriteDenied.Add("/destination");
        var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(fileSystem.GetDirectory("/source"), fileSystem.GetDirectory("/destination"), FileSystemSynchronizeMode.OneWay);
        var failures = 0;
        synchronizer.SyncFailed += (_, _) => Interlocked.Increment(ref failures);
        synchronizer.Enabled = true;
        await WaitUntil(() => failures > 0);

        synchronizer.Dispose();
        await Task.Delay(300);
        var failuresBeforeTheRetry = failures;
        operations.WriteDenied.Clear();
        await Task.Delay(1500);

        Assert.False(synchronizer.Enabled);
        Assert.Equal(failuresBeforeTheRetry, failures);
        Assert.False(fileSystem.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public async Task ForceSyncAsync_WaitForSyncDuringAFailingPass_StartsWithoutThePauseAsync()
    {
        using var release = new ManualResetEventSlim();
        var attempts = new ConcurrentQueue<int>();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true, WriteStarting = () => release.Wait(5000) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        synchronizer.SyncFailed += (_, e) => attempts.Enqueue(e.Attempt);
        var firstPass = synchronizer.ForceSyncAsync();
        await WaitUntil(() => operations.MaxParallelWrites > 0);

        synchronizer.WaitForSync(0);
        var secondPass = synchronizer.ForceSyncAsync();
        release.Set();
        await Task.WhenAll(firstPass, secondPass);

        Assert.Equal([1, 1], attempts.Take(2));
    }

    [Fact]
    public async Task ForceSyncAsync_WaitingRetry_SynchronizesAlsoAfterDisablingAsync()
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        using var release = new ManualResetEventSlim();
        foreach (var name in new[] { "/first", "/second", "/third" })
        {
            operations.WriteDenied.Add(name);
            synchronizer.Add(source, fileSystem.GetDirectory(name), FileSystemSynchronizeMode.OneWay);
        }
        var blocked = 0;
        synchronizer.SyncFailed += (_, e) =>
        {
            if (e.Destination.FullName == "/first")
                return;

            Interlocked.Increment(ref blocked);
            release.Wait(5000);
        };
        synchronizer.Enabled = true;
        await WaitUntil(() => blocked == 2);
        Assert.Equal(2, blocked);
        operations.WriteDenied.Clear();

        _ = synchronizer.ForceSyncAsync();
        await Task.Delay(300);
        synchronizer.Enabled = false;
        release.Set();

        await WaitUntil(() => fileSystem.GetFile("/first/a.txt").Exists);
        Assert.True(fileSystem.GetFile("/first/a.txt").Exists);
    }

    [Fact]
    public async Task Enabled_ManyChanges_RunsOnePassOfThePairAtATimeAsync()
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory());
        var destination = new FileSystem(operations).GetDirectory("/destination");
        var source = GetExistedDirectory();
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;

        for (var i = 0; i < 20; i++)
            source.GetFile($"2026/{i}.txt").WriteAllText($"{i}");

        await WaitUntil(() => Enumerable.Range(0, 20).All(x => destination.GetFile($"2026/{x}.txt").Exists));
        Assert.True(destination.GetFile("2026/19.txt").Exists);
        Assert.Equal(1, operations.MaxParallelWrites);
    }

    [Theory]
    [InlineData("/source", "/destination")]
    [InlineData("/source", "/destination", "/source", "/second-destination")]
    [InlineData("/source", "/destination", "/second-source", "/second-destination")]
    [InlineData("/site/build/output", "/site")]
    [InlineData("source", "/destination")]
    [InlineData("/source", "/destination", "second-source", "second-destination")]
    public async Task Enabled_StorageWithoutHash_IgnoresItsOwnWritesAsync(params string[] pairs)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home/user" });
        foreach (var pair in pairs.Chunk(2))
            fileSystem.GetFile(pair[0] + "/a.txt").WriteAllText("a");
        var writes = 0;
        fileSystem.Created += (_, _) => Interlocked.Increment(ref writes);
        fileSystem.Changed += (_, _) => Interlocked.Increment(ref writes);
        using var synchronizer = new FileSystemLinkSynchronizer();
        foreach (var pair in pairs.Chunk(2))
            synchronizer.Add(fileSystem.GetDirectory(pair[0]), fileSystem.GetDirectory(pair[1]), FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitUntil(() => pairs.Chunk(2).All(x => fileSystem.GetFile(x[1] + "/a.txt").Exists));
        await Task.Delay(300);
        var writesOfTheFirstPass = writes;

        await Task.Delay(500);

        Assert.All(pairs.Chunk(2), x => Assert.True(fileSystem.GetFile(x[1] + "/a.txt").Exists));
        Assert.Equal(writesOfTheFirstPass, writes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Enabled_WorkingDirectoryNotAvailable_CopiesTheChangeAndStopsAsync(bool isDelayed)
    {
        using var release = new ManualResetEventSlim(!isDelayed);
        var operations = new SlowWriteOperations(new FileSystem(new PrefixFileSystemOperations()))
        {
            WorkingDirectoryRequested = () =>
            {
                release.Wait(10000);
                throw new IOException("The working directory is not available.");
            }
        };
        var fileSystem = new FileSystem(operations);
        using var synchronizer = new FileSystemLinkSynchronizer();
        foreach (var (source, destination) in new[] { ("/reports", "/reports-backup"), ("invoices", "invoices-backup") })
        {
            fileSystem.GetFile(source + "/january.txt").WriteAllText("draft");
            synchronizer.Add(fileSystem.GetDirectory(source), fileSystem.GetDirectory(destination), FileSystemSynchronizeMode.OneWay);
        }
        synchronizer.Enabled = true;
        await WaitUntil(() => fileSystem.GetFile("/reports-backup/january.txt").Exists && fileSystem.GetFile("invoices-backup/january.txt").Exists);
        await Task.Delay(300);
        var writes = 0;
        operations.WriteStarting = () => Interlocked.Increment(ref writes);

        fileSystem.GetFile("/reports/january.txt").WriteAllText("final");

        await WaitUntil(() => fileSystem.GetFile("/reports-backup/january.txt").ReadAllText() == "final");
        Assert.Equal("final", fileSystem.GetFile("/reports-backup/january.txt").ReadAllText());
        release.Set();
        await Task.Delay(300);
        var writesOfTheChange = writes;
        await Task.Delay(500);
        Assert.Equal(writesOfTheChange, writes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Enabled_ParentOfASourceInAnotherDestination_PropagatesItsChangeAsync(bool isMoved)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("/incoming/2026/readme.txt").WriteAllText("readme");
        fileSystem.GetFile("/data/2026/reports/january.txt").WriteAllText("draft");
        fileSystem.GetFile("/data/next/reports/january.txt").WriteAllText("final");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(fileSystem.GetDirectory("/incoming"), fileSystem.GetDirectory("/data"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory("/data/2026/reports"), fileSystem.GetDirectory("/public"), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);
        synchronizer.Enabled = true;
        await WaitUntil(() => fileSystem.GetFile("/public/january.txt").Exists);
        await Task.Delay(300);

        if (isMoved)
            fileSystem.GetDirectory("/data/2026").Move(fileSystem.GetDirectory("/data/2025"));
        else
            fileSystem.GetDirectory("/data/2026").Delete(true);
        fileSystem.GetDirectory("/data/next").Move(fileSystem.GetDirectory("/data/2026"));

        await WaitUntil(() => fileSystem.GetFile("/public/january.txt") is { Exists: true } file && file.ReadAllText() == "final");
        Assert.Equal("final", fileSystem.GetFile("/public/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData("/Shared", "/shared")]
    [InlineData("shared", "/home/user/shared")]
    [InlineData("/home/user/shared", "shared")]
    [InlineData("/home/user/shared", "./Shared")]
    public async Task Enabled_SourceIsAnotherDestinationWithAnotherName_PropagatesItsChangeAsync(string destination, string source)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations(StringComparison.OrdinalIgnoreCase) { WorkingDirectory = "/home/user" });
        var incoming = GetExistedDirectory();
        incoming.GetFile("january.txt").WriteAllText("draft");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(incoming, fileSystem.GetDirectory(destination), FileSystemSynchronizeMode.OneWay);
        synchronizer.Add(fileSystem.GetDirectory(source), fileSystem.GetDirectory("/public"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitUntil(() => fileSystem.GetFile("/public/january.txt").Exists);
        await Task.Delay(300);

        incoming.GetFile("january.txt").WriteAllText("final");

        await WaitUntil(() => fileSystem.GetFile("/public/january.txt").ReadAllText() == "final");
        Assert.Equal("final", fileSystem.GetFile("/public/january.txt").ReadAllText());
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Enabled_SetFalseAfterAWaitThatTimedOut_CancelsTheQueuedSynchronizationAsync(bool hasAnotherWait)
    {
        using var release = new ManualResetEventSlim();
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { WriteStarting = () => release.Wait(30000) };
        var destination = new FileSystem(operations).GetDirectory("/destination");
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitUntil(() => operations.MaxParallelWrites > 0, 30000);
        source.GetFile("b.txt").WriteAllText("b");
        await Task.Delay(300);

        synchronizer.WaitForSync(20);
        var waiting = hasAnotherWait ? await StartWaitForSyncAsync(synchronizer) : Task.CompletedTask;
        synchronizer.Enabled = false;
        release.Set();
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));
        await WaitUntil(() => destination.GetFile("a.txt").Exists);
        await Task.Delay(500);

        Assert.True(destination.GetFile("a.txt").Exists);
        Assert.False(destination.GetFile("b.txt").Exists);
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
    public void Add_SourceCannotBeWatched_LeavesThePairUnregistered()
    {
        var fileSystem = WatchFailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetDirectory("/reports");
        source.Create();
        operations.WatchDenied.Add(source.FullName);
        using var synchronizer = new FileSystemLinkSynchronizer { Enabled = true };

        Assert.Throws<IOException>(() => synchronizer.Add(source, fileSystem.GetDirectory("/backup"), FileSystemSynchronizeMode.OneWay));

        Assert.False(synchronizer.Remove(source, fileSystem.GetDirectory("/backup")));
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForSync_WaitingRetry_SynchronizesThePairAsync(bool enabled)
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/destination");
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, fileSystem.GetDirectory("/destination"), FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = enabled;
        await synchronizer.ForceSyncAsync();
        operations.WriteDenied.Clear();

        Assert.NotEqual(true, synchronizer.Synchronized);
        synchronizer.WaitForSync(5000);

        Assert.True(fileSystem.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public async Task WaitForSync_DisabledAfterAFailure_SynchronizesThePairAsync()
    {
        var memory = MemoryFileSystem.CreateMemory();
        var operations = new SlowWriteOperations(memory) { IsWriteDenied = true };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        var failed = new TaskCompletionSource();
        synchronizer.SyncFailed += (_, _) => failed.TrySetResult();
        synchronizer.Enabled = true;
        await failed.Task;
        synchronizer.Enabled = false;
        operations.IsWriteDenied = false;

        synchronizer.WaitForSync(5000);

        Assert.True(memory.GetFile("/destination/a.txt").Exists);
    }

    [Fact]
    public async Task WaitForSync_CalledDuringAFailingPass_WaitsForTheRetryAsync()
    {
        using var release = new ManualResetEventSlim();
        var memory = MemoryFileSystem.CreateMemory();
        var operations = new SlowWriteOperations(memory) { IsWriteDenied = true, WriteStarting = () => release.Wait(5000) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        synchronizer.SyncFailed += (_, _) => operations.IsWriteDenied = false;
        _ = synchronizer.ForceSyncAsync();
        await WaitUntil(() => operations.MaxParallelWrites > 0);

        var waiting = Task.Run(synchronizer.WaitForSync);
        await Task.Delay(100);
        release.Set();
        await waiting.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(memory.GetFile("/destination/a.txt").Exists);
    }

    [Theory]
    [InlineData(true, 5000)]
    [InlineData(false, 5000)]
    [InlineData(false, 20)]
    public void WaitForSync_FailingPair_KeepsThePauseBetweenAttempts(bool enabled, int timeout)
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true, WriteStarting = () => Thread.Sleep(100) };
        using var synchronizer = new FileSystemLinkSynchronizer();
        AddPair(synchronizer, operations);
        var attempts = new ConcurrentQueue<(int Number, TimeSpan Time)>();
        var stopwatch = Stopwatch.StartNew();
        synchronizer.SyncFailed += (_, e) => attempts.Enqueue((e.Attempt, stopwatch.Elapsed));
        synchronizer.Enabled = enabled;

        while (attempts.Count < 2 && stopwatch.ElapsedMilliseconds < 5000)
            synchronizer.WaitForSync(timeout);

        Assert.Equal([1, 2], attempts.Select(x => x.Number));
        Assert.InRange((attempts.Last().Time - attempts.First().Time).TotalMilliseconds, 900, 5000);
    }

    [Fact]
    public async Task WaitForSync_AbandonedPair_StartsANewSeriesOfAttemptsAsync()
    {
        var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
        using var synchronizer = new FastRetrySynchronizer();
        AddPair(synchronizer, operations);
        var attempts = new ConcurrentQueue<int>();
        synchronizer.SyncFailed += (_, e) => attempts.Enqueue(e.Attempt);
        await EnableUntilAbandonedAsync(synchronizer);

        synchronizer.WaitForSync(5000);

        Assert.Equal([.. Enumerable.Range(1, 11), 1], attempts.Take(12));
    }

    [Theory]
    [InlineData(nameof(FileSystemLinkSynchronizer.Remove), false)]
    [InlineData(nameof(FileSystemLinkSynchronizer.Dispose), false)]
    [InlineData(nameof(FileSystemLinkSynchronizer.ForceSyncAsync), false)]
    [InlineData(nameof(FileSystemLinkSynchronizer.ForceSyncAsync), true)]
    public async Task WaitForSync_RetryCanceled_ReturnsBeforeThePauseEndsAsync(string method, bool isRepaired)
    {
        var shortestWait = double.MaxValue;

        // A busy machine can delay a round, but a wait for the retry itself never ends sooner.
        for (var i = 0; i < 5 && shortestWait > 900; i++)
        {
            var operations = new SlowWriteOperations(MemoryFileSystem.CreateMemory()) { IsWriteDenied = true };
            using var synchronizer = new FileSystemLinkSynchronizer();
            var source = AddPair(synchronizer, operations);
            var stopwatch = new Stopwatch();
            DirectoryLink? destination = null;
            synchronizer.SyncFailed += (_, e) =>
            {
                destination = (DirectoryLink)e.Destination;
                stopwatch.Start();
            };
            await synchronizer.ForceSyncAsync();
            operations.IsWriteDenied = !isRepaired;

            var waiting = Task.Run(synchronizer.WaitForSync);
            await Task.Delay(100);
            if (method == nameof(synchronizer.Remove))
                synchronizer.Remove(source, destination!);
            else if (method == nameof(synchronizer.Dispose))
                synchronizer.Dispose();
            else
                _ = synchronizer.ForceSyncAsync();
            await waiting.WaitAsync(TimeSpan.FromSeconds(5));

            shortestWait = Math.Min(shortestWait, stopwatch.Elapsed.TotalMilliseconds);
        }

        Assert.InRange(shortestWait, 0, 900);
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

    private DirectoryLink AddPair(FileSystemLinkSynchronizer synchronizer, SlowWriteOperations operations)
    {
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/source");
        source.GetFile("a.txt").WriteAllText("a");
        synchronizer.Add(source, new FileSystem(operations).GetDirectory("/destination"), FileSystemSynchronizeMode.OneWay);
        return source;
    }
    private static async Task<FileSystemLinkSyncFailedEventArgs> EnableUntilAbandonedAsync(FileSystemLinkSynchronizer synchronizer)
    {
        var abandoned = new TaskCompletionSource<FileSystemLinkSyncFailedEventArgs>();
        synchronizer.SyncFailed += (_, e) =>
        {
            if (!e.WillRetry)
                abandoned.TrySetResult(e);
        };
        synchronizer.Enabled = true;
        var failure = await abandoned.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // The event is raised before the attempt ends
        await Task.Delay(100);

        return failure;
    }
    private static async Task<Task> StartWaitForSyncAsync(FileSystemLinkSynchronizer synchronizer)
    {
        Thread? thread = null;
        var waiting = Task.Factory.StartNew(() =>
        {
            thread = Thread.CurrentThread;
            synchronizer.WaitForSync();
        }, TaskCreationOptions.LongRunning);
        await WaitUntil(() => thread?.ThreadState.HasFlag(System.Threading.ThreadState.WaitSleepJoin) == true);

        return waiting;
    }
    private static void CountSlowWrite(ref int writes)
    {
        Interlocked.Increment(ref writes);
        Thread.Sleep(300);
    }
    private static async Task WaitUntil(Func<bool> condition, int timeout = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeout);
        while (!condition() && DateTime.UtcNow < deadline)
            await Task.Delay(50);
    }

    private sealed class SlowWriteOperations(FileSystem system) : ProxyFileSystemOperations(system)
    {
        private int _writes;

        public int MaxParallelWrites { get; private set; }
        public bool IsWriteDenied { get; set; }
        public Action? WriteStarting { get; set; }
        public Action? WorkingDirectoryRequested { get; set; }


        public override IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
        {
            if (fullName == PathUtils.CurrentSegment)
                WorkingDirectoryRequested?.Invoke();

            return base.GetLinkInfo(fullName);
        }
        public override IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
        {
            var writes = Interlocked.Increment(ref _writes);
            lock (this)
                MaxParallelWrites = Math.Max(MaxParallelWrites, writes);

            WriteStarting?.Invoke();
            Thread.Sleep(20);

            try
            {
                if (IsWriteDenied)
                    throw new IOException("The write is denied.");

                return base.WriteFile(file, stream, overwrite);
            }
            finally
            {
                Interlocked.Decrement(ref _writes);
            }
        }
    }
    private sealed class FastRetrySynchronizer : FileSystemLinkSynchronizer
    {
        public ConcurrentQueue<int> SkippedPauses { get; } = [];


        internal override int GetRetryDelay(int attempt)
        {
            SkippedPauses.Enqueue(base.GetRetryDelay(attempt));
            return 1;
        }
    }
    private sealed class FinalizerProbe : FileSystemLinkSynchronizer
    {
        public void DisposeAsFinalizerWould() => Dispose(false);
    }
}
