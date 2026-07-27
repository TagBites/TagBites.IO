using System.IO;
using TagBites.IO.Operations;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", "Operation wrappers")]
public class OperationWrapperTests : IDisposable
{
    // Counting is scoped by an AsyncLocal marker, because TaskFactory is global state that other tests keep using in parallel.
    private static readonly AsyncLocal<Counter?> s_counter = new();

    private readonly Func<Func<Task>, CancellationToken, Task> _originalFactory = GlobalFileSystemConfig.TaskFactory;
    private readonly FileSystem _fileSystem = FileSystem.CreateMemory();

    public OperationWrapperTests()
    {
        GlobalFileSystemConfig.TaskFactory = (action, token) =>
        {
            s_counter.Value?.Increment();
            return Task.Run(action, token);
        };
    }

    public void Dispose() => GlobalFileSystemConfig.TaskFactory = _originalFactory;


    #region Task factory routing

    [Theory]
    [InlineData(nameof(IFileSystemReadOperations.GetLinkInfo))]
    [InlineData(nameof(IFileSystemReadOperations.ReadFile))]
    [InlineData(nameof(IFileSystemReadOperations.GetLinks))]
    [InlineData(nameof(IFileSystemWriteOperations.WriteFile))]
    [InlineData(nameof(IFileSystemWriteOperations.MoveFile))]
    [InlineData(nameof(IFileSystemWriteOperations.DeleteFile))]
    [InlineData(nameof(IFileSystemWriteOperations.CreateDirectory))]
    [InlineData(nameof(IFileSystemWriteOperations.MoveDirectory))]
    [InlineData(nameof(IFileSystemWriteOperations.DeleteDirectory))]
    [InlineData(nameof(IFileSystemWriteOperations.UpdateMetadata))]
    public void AsyncToSyncWrite_EveryMember_SchedulesExactlyOneTask(string member)
    {
        var wrapper = new AsyncToSyncWriteOperationsWrapper(new FakeAsyncOperations());

        var count = Count(() => InvokeWrite(wrapper, member));

        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData(nameof(IFileSystemHistoryOperations.GetFileVersionInfo))]
    [InlineData(nameof(IFileSystemHistoryOperations.ReadFileVersion))]
    [InlineData(nameof(IFileSystemHistoryOperations.DeleteFileVersion))]
    [InlineData(nameof(IFileSystemHistoryOperations.GetFileVersions))]
    public void AsyncToSyncHistory_EveryAsyncMember_SchedulesExactlyOneTask(string member)
    {
        var wrapper = new AsyncToSyncHistoryOperationsWrapper(new FakeAsyncOperations());

        var count = Count(() => InvokeHistory(wrapper, member));

        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData(nameof(IFileSystemHistoryOperations.HasReadAccess))]
    [InlineData(nameof(IFileSystemHistoryOperations.HasWriteAccess))]
    public void AsyncToSyncHistory_SynchronousMember_SchedulesNoTask(string member)
    {
        var wrapper = new AsyncToSyncHistoryOperationsWrapper(new FakeAsyncOperations());

        var count = Count(() => InvokeHistory(wrapper, member));

        Assert.Equal(0, count);
    }

    [Fact]
    public void AsyncToSyncDirectReadWrite_OpenFileStream_SchedulesExactlyOneTask()
    {
        var wrapper = new AsyncToSyncDirectReadWriteOperationsWrapper(new FakeAsyncOperations());

        var count = Count(() => wrapper.OpenFileStream(File, FileAccess.Read, false).Dispose());

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SyncToAsyncWrapper_DoesNotUseTheTaskFactoryAsync()
    {
        var wrapper = new SyncToAsyncWriteOperationsWrapper(new FakeSyncOperations());

        var count = await CountAsync(async () =>
        {
            await wrapper.GetLinkInfoAsync("/a.txt");
            await wrapper.WriteFileAsync(File, new MemoryStream(), true);
            await wrapper.DeleteFileAsync(File);
        });

        Assert.Equal(0, count);
    }

    #endregion

    #region Async to sync delegation

    [Fact]
    public void AsyncToSyncRead_ForwardsEveryMember()
    {
        var operations = new FakeAsyncOperations();
        var wrapper = new AsyncToSyncReadOperationsWrapper(operations);

        Assert.Equal("fake", wrapper.Kind);
        Assert.Equal("fake name", wrapper.Name);

        wrapper.GetLinkInfo("/a.txt");
        wrapper.ReadFile(File, new MemoryStream());
        wrapper.GetLinks(Directory, new FileSystem.ListingOptions());

        Assert.Equal([nameof(FakeAsyncOperations.GetLinkInfoAsync), nameof(FakeAsyncOperations.ReadFileAsync), nameof(FakeAsyncOperations.GetLinksAsync)], operations.Items);
    }

    [Fact]
    public void AsyncToSyncWrite_ForwardsEveryMember()
    {
        var operations = new FakeAsyncOperations();
        var wrapper = new AsyncToSyncWriteOperationsWrapper(operations);

        wrapper.WriteFile(File, new MemoryStream(), true);
        wrapper.MoveFile(File, File, true);
        wrapper.DeleteFile(File);
        wrapper.CreateDirectory(Directory);
        wrapper.MoveDirectory(Directory, Directory);
        wrapper.DeleteDirectory(Directory, true);
        wrapper.UpdateMetadata(File, new FileSystemLinkMetadata());

        Assert.Equal(
        [
            nameof(FakeAsyncOperations.WriteFileAsync),
            nameof(FakeAsyncOperations.MoveFileAsync),
            nameof(FakeAsyncOperations.DeleteFileAsync),
            nameof(FakeAsyncOperations.CreateDirectoryAsync),
            nameof(FakeAsyncOperations.MoveDirectoryAsync),
            nameof(FakeAsyncOperations.DeleteDirectoryAsync),
            nameof(FakeAsyncOperations.UpdateMetadataAsync)
        ], operations.Items);
    }

    [Fact]
    public void AsyncToSyncDirectReadWrite_ForwardsEveryMember()
    {
        var operations = new FakeAsyncOperations { SupportedDirectAccess = FileAccess.Read };
        var wrapper = new AsyncToSyncDirectReadWriteOperationsWrapper(operations);

        Assert.Equal(FileAccess.Read, wrapper.GetSupportedDirectAccess(File));
        wrapper.OpenFileStream(File, FileAccess.Read, false).Dispose();

        Assert.Equal([nameof(FakeAsyncOperations.GetSupportedDirectAccess), nameof(FakeAsyncOperations.OpenFileStreamAsync)], operations.Items);
    }

    [Fact]
    public void AsyncToSyncHistory_ForwardsEveryMember()
    {
        var operations = new FakeAsyncOperations { ReadAccess = false, WriteAccess = false };
        var wrapper = new AsyncToSyncHistoryOperationsWrapper(operations);

        wrapper.GetFileVersionInfo(File, DateTime.Now);
        Assert.False(wrapper.HasReadAccess(Version));
        Assert.False(wrapper.HasWriteAccess(Version));
        wrapper.ReadFileVersion(Version).Dispose();
        wrapper.DeleteFileVersion(Version);
        wrapper.GetFileVersions(File);

        Assert.Equal(
        [
            nameof(FakeAsyncOperations.GetFileVersionInfoAsync),
            nameof(FakeAsyncOperations.HasReadAccess),
            nameof(FakeAsyncOperations.HasWriteAccess),
            nameof(FakeAsyncOperations.ReadFileVersionAsync),
            nameof(FakeAsyncOperations.DeleteFileVersionAsync),
            nameof(FakeAsyncOperations.GetFileVersionsAsync)
        ], operations.Items);
    }

    #endregion

    #region Sync to async delegation

    [Fact]
    public async Task SyncToAsyncRead_ForwardsEveryMemberAsync()
    {
        var operations = new FakeSyncOperations();
        var wrapper = new SyncToAsyncReadOperationsWrapper(operations);

        Assert.Equal("fake", wrapper.Kind);
        Assert.Equal("fake name", wrapper.Name);

        await wrapper.GetLinkInfoAsync("/a.txt");
        await wrapper.ReadFileAsync(File, new MemoryStream());
        await wrapper.GetLinksAsync(Directory, new FileSystem.ListingOptions());

        Assert.Equal([nameof(FakeSyncOperations.GetLinkInfo), nameof(FakeSyncOperations.ReadFile), nameof(FakeSyncOperations.GetLinks)], operations.Items);
    }

    [Fact]
    public async Task SyncToAsyncWrite_ForwardsEveryMemberAsync()
    {
        var operations = new FakeSyncOperations();
        var wrapper = new SyncToAsyncWriteOperationsWrapper(operations);

        await wrapper.WriteFileAsync(File, new MemoryStream(), true);
        await wrapper.MoveFileAsync(File, File, true);
        await wrapper.DeleteFileAsync(File);
        await wrapper.CreateDirectoryAsync(Directory);
        await wrapper.MoveDirectoryAsync(Directory, Directory);
        await wrapper.DeleteDirectoryAsync(Directory, true);
        await wrapper.UpdateMetadataAsync(File, new FileSystemLinkMetadata());

        Assert.Equal(
        [
            nameof(FakeSyncOperations.WriteFile),
            nameof(FakeSyncOperations.MoveFile),
            nameof(FakeSyncOperations.DeleteFile),
            nameof(FakeSyncOperations.CreateDirectory),
            nameof(FakeSyncOperations.MoveDirectory),
            nameof(FakeSyncOperations.DeleteDirectory),
            nameof(FakeSyncOperations.UpdateMetadata)
        ], operations.Items);
    }

    [Fact]
    public async Task SyncToAsyncDirectReadWrite_ForwardsEveryMemberAsync()
    {
        var operations = new FakeSyncOperations { SupportedDirectAccess = FileAccess.Write };
        var wrapper = new SyncToAsyncDirectReadWriteOperationsWrapper(operations);

        Assert.Equal(FileAccess.Write, wrapper.GetSupportedDirectAccess(File));
        (await wrapper.OpenFileStreamAsync(File, FileAccess.Write, true)).Dispose();

        Assert.Equal([nameof(FakeSyncOperations.GetSupportedDirectAccess), nameof(FakeSyncOperations.OpenFileStream)], operations.Items);
    }

    [Fact]
    public async Task SyncToAsyncHistory_ForwardsEveryMemberAsync()
    {
        var operations = new FakeSyncOperations { ReadAccess = false, WriteAccess = false };
        var wrapper = new SyncToAsyncHistoryOperationsWrapper(operations);

        await wrapper.GetFileVersionInfoAsync(File, DateTime.Now);
        Assert.False(wrapper.HasReadAccess(Version));
        Assert.False(wrapper.HasWriteAccess(Version));
        (await wrapper.ReadFileVersionAsync(Version)).Dispose();
        await wrapper.DeleteFileVersionAsync(Version);
        await wrapper.GetFileVersionsAsync(File);

        Assert.Equal(
        [
            nameof(FakeSyncOperations.GetFileVersionInfo),
            nameof(FakeSyncOperations.HasReadAccess),
            nameof(FakeSyncOperations.HasWriteAccess),
            nameof(FakeSyncOperations.ReadFileVersion),
            nameof(FakeSyncOperations.DeleteFileVersion),
            nameof(FakeSyncOperations.GetFileVersions)
        ], operations.Items);
    }

    #endregion

    #region Guards

    [Fact]
    public void Constructors_NullOperations_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new AsyncToSyncDirectReadWriteOperationsWrapper(null!));
        Assert.Throws<ArgumentNullException>(() => new AsyncToSyncHistoryOperationsWrapper(null!));
        Assert.Throws<ArgumentNullException>(() => new SyncToAsyncDirectReadWriteOperationsWrapper(null!));
        Assert.Throws<ArgumentNullException>(() => new SyncToAsyncHistoryOperationsWrapper(null!));
    }

    #endregion

    private FileLink File => _fileSystem.GetFile("/a.txt");
    private DirectoryLink Directory => _fileSystem.GetDirectory("/d");
    private FileVersionLink Version => new(File, new FileSystem.NotFoundFileVersionLinkInfo(DateTime.Now));

    private void InvokeWrite(AsyncToSyncWriteOperationsWrapper wrapper, string member)
    {
        switch (member)
        {
            case nameof(IFileSystemReadOperations.GetLinkInfo): wrapper.GetLinkInfo("/a.txt"); break;
            case nameof(IFileSystemReadOperations.ReadFile): wrapper.ReadFile(File, new MemoryStream()); break;
            case nameof(IFileSystemReadOperations.GetLinks): wrapper.GetLinks(Directory, new FileSystem.ListingOptions()); break;
            case nameof(IFileSystemWriteOperations.WriteFile): wrapper.WriteFile(File, new MemoryStream(), true); break;
            case nameof(IFileSystemWriteOperations.MoveFile): wrapper.MoveFile(File, File, true); break;
            case nameof(IFileSystemWriteOperations.DeleteFile): wrapper.DeleteFile(File); break;
            case nameof(IFileSystemWriteOperations.CreateDirectory): wrapper.CreateDirectory(Directory); break;
            case nameof(IFileSystemWriteOperations.MoveDirectory): wrapper.MoveDirectory(Directory, Directory); break;
            case nameof(IFileSystemWriteOperations.DeleteDirectory): wrapper.DeleteDirectory(Directory, true); break;
            case nameof(IFileSystemWriteOperations.UpdateMetadata): wrapper.UpdateMetadata(File, new FileSystemLinkMetadata()); break;
            default: throw new ArgumentOutOfRangeException(nameof(member), member, null);
        }
    }
    private void InvokeHistory(AsyncToSyncHistoryOperationsWrapper wrapper, string member)
    {
        switch (member)
        {
            case nameof(IFileSystemHistoryOperations.GetFileVersionInfo): wrapper.GetFileVersionInfo(File, DateTime.Now); break;
            case nameof(IFileSystemHistoryOperations.HasReadAccess): wrapper.HasReadAccess(Version); break;
            case nameof(IFileSystemHistoryOperations.HasWriteAccess): wrapper.HasWriteAccess(Version); break;
            case nameof(IFileSystemHistoryOperations.ReadFileVersion): wrapper.ReadFileVersion(Version).Dispose(); break;
            case nameof(IFileSystemHistoryOperations.DeleteFileVersion): wrapper.DeleteFileVersion(Version); break;
            case nameof(IFileSystemHistoryOperations.GetFileVersions): wrapper.GetFileVersions(File); break;
            default: throw new ArgumentOutOfRangeException(nameof(member), member, null);
        }
    }

    private static int Count(Action action)
    {
        var counter = new Counter();
        s_counter.Value = counter;

        try
        {
            action();
        }
        finally
        {
            s_counter.Value = null;
        }

        return counter.Value;
    }
    private static async Task<int> CountAsync(Func<Task> action)
    {
        var counter = new Counter();
        s_counter.Value = counter;

        try
        {
            await action();
        }
        finally
        {
            s_counter.Value = null;
        }

        return counter.Value;
    }

    private sealed class Counter
    {
        private int _value;

        public int Value => _value;

        public void Increment() => Interlocked.Increment(ref _value);
    }
}
