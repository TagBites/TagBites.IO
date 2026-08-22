using TagBites.IO.Operations;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(ProxyFileSystemOperations))]
public class ProxyFileSystemOperationsTests
{
    [Fact]
    public void Read_ForwardsToInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal("content", fileSystem.GetFile("/file.txt").ReadAllText());
    }

    [Fact]
    public void Write_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetFile("/file.txt").WriteAllText("content");

        Assert.Equal("content", inner.GetFile("/file.txt").ReadAllText());
    }

    [Fact]
    public void GetLinks_ForwardsToInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("a");
        inner.GetFile("/b.txt").WriteAllText("b");
        var fileSystem = CreateProxy(inner, out _);

        var names = fileSystem.GetDirectory("/").GetFiles().Select(x => x.Name).OrderBy(x => x);

        Assert.Equal(["a.txt", "b.txt"], names);
    }

    [Fact]
    public void KindAndName_ComeFromInnerFileSystem()
    {
        var inner = new FileSystem(new FakeSyncOperations());
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal(inner.Kind, fileSystem.Kind);
        Assert.Equal("fake name", fileSystem.Name);
    }

    [Fact]
    public void MetadataSupport_ComesFromInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal(inner.SupportsHiddenAttribute, fileSystem.SupportsHiddenAttribute);
        Assert.Equal(inner.SupportsReadOnlyAttribute, fileSystem.SupportsReadOnlyAttribute);
        Assert.Equal(inner.SupportsLastWriteTimeAttributes, fileSystem.SupportsLastWriteTimeAttributes);
        Assert.Equal(inner.SupportsConcurrentWriteOperations, fileSystem.SupportsConcurrentWriteOperations);
    }

    [Fact]
    public void OverriddenMember_InterceptsTheOperation()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out var operations);

        fileSystem.GetFile("/file.txt").WriteAllText("content");
        fileSystem.GetDirectory("/directory").Create();

        Assert.Equal(["WriteFile", "CreateDirectory"], operations.Items);
    }

    [Fact]
    public void System_PointsAtTheInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        CreateProxy(inner, out var operations);

        Assert.Same(inner, operations.Inner);
    }

    [Fact]
    public void Dispose_DisposesTheInnerFileSystem()
    {
        var operations = new FakeSyncOperations();
        var fileSystem = CreateProxy(new FileSystem(operations), out _);

        fileSystem.Dispose();

        Assert.True(operations.Disposed);
    }

    [Fact]
    public void FileHistory_InnerFileSystemWithoutHistory_StaysUnsupported()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);
        var file = fileSystem.GetFile("/file.txt");
        file.WriteAllText("content");

        // A proxy forwards capabilities, it cannot add them - the inner file system has no history operations.
        Assert.Throws<NotSupportedException>(() => file.GetHistoryVersions());
    }

    [Fact]
    public void Watcher_InnerFileSystemWithoutWatcher_FallsBackToTheGenericWatcher()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);
        var file = fileSystem.GetFile("/file.txt");

        using var watcher = file.CreateWatcher();

        Assert.False(fileSystem.SupportsWatcher);
        Assert.NotNull(watcher);
    }

    [Fact]
    public void MoveFile_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetFile("/a.txt").Move(fileSystem.GetFile("/b.txt"));

        Assert.False(inner.GetFile("/a.txt").Exists);
        Assert.Equal("content", inner.GetFile("/b.txt").ReadAllText());
    }

    [Fact]
    public void MoveDirectory_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetDirectory("/a").Move(fileSystem.GetDirectory("/b"));

        Assert.False(inner.GetDirectory("/a").Exists);
        Assert.Equal("content", inner.GetFile("/b/file.txt").ReadAllText());
    }

    [Fact]
    public void DeleteFile_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetFile("/a.txt").Delete();

        Assert.False(inner.GetFile("/a.txt").Exists);
    }

    [Fact]
    public void DeleteDirectory_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetDirectory("/a").Delete(true);

        Assert.False(inner.GetDirectory("/a").Exists);
    }

    [Fact]
    public void UpdateMetadata_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetFile("/a.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true });

        Assert.True(inner.GetFile("/a.txt").IsHidden);
    }

    [Fact]
    public void OpenStream_ForwardsDirectAccessToInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        using var stream = fileSystem.GetFile("/a.txt").OpenRead();
        using var reader = new StreamReader(stream);

        Assert.Equal("content", reader.ReadToEnd());
    }

    [Fact]
    public async Task WriteAndReadAsync_ReachInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetFile("/a.txt").WriteAllTextAsync("content");

        Assert.Equal("content", await inner.GetFile("/a.txt").ReadAllTextAsync());
        Assert.Equal("content", await fileSystem.GetFile("/a.txt").ReadAllTextAsync());
    }

    [Fact]
    public async Task CreateAndListDirectoryAsync_ReachInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetDirectory("/a").CreateAsync();
        await fileSystem.GetFile("/a/file.txt").WriteAllTextAsync("content");

        var files = await fileSystem.GetDirectory("/a").GetFilesAsync();

        Assert.True(inner.GetDirectory("/a").Exists);
        Assert.Equal(["file.txt"], files.Select(x => x.Name));
    }

    [Fact]
    public async Task DeleteAsync_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetFile("/a/file.txt").DeleteAsync();
        await fileSystem.GetDirectory("/a").DeleteAsync();

        Assert.False(inner.GetDirectory("/a").Exists);
    }

    [Fact]
    public async Task UpdateMetadataAsync_ReachesInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetFile("/a.txt").UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });

        Assert.True(inner.GetFile("/a.txt").IsReadOnly);
    }

    [Fact]
    public void ToInnerLink_CalledTwice_ReturnsTheCachedLink()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out var operations);
        var file = fileSystem.GetFile("/a.txt");

        var first = operations.ToInner(file);
        var second = operations.ToInner(file);

        Assert.Same(first, second);
        Assert.Same(inner, first.FileSystem);
        Assert.Equal(file.FullName, first.FullName);
    }

    [Fact]
    public void ToInnerLink_Directory_ReturnsLinkInInnerFileSystem()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/a/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out var operations);
        var directory = fileSystem.GetDirectory("/a");

        var first = operations.ToInner(directory);
        var second = operations.ToInner(directory);

        Assert.Same(first, second);
        Assert.Same(inner, first.FileSystem);
    }

    #region Forwarding to the inner file system

    [Fact]
    public async Task ReadAsync_ForwardsToInnerFileSystemAsync()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal("content", await fileSystem.GetFile("/file.txt").ReadAllTextAsync());
    }

    [Fact]
    public async Task MoveFileAsync_ReachesInnerFileSystemAsync()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/draft.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetFile("/draft.txt").MoveAsync(fileSystem.GetFile("/final.txt"));

        Assert.False(inner.GetFile("/draft.txt").Exists);
        Assert.Equal("content", inner.GetFile("/final.txt").ReadAllText());
    }

    [Fact]
    public async Task MoveDirectoryAsync_ReachesInnerFileSystemAsync()
    {
        var inner = MemoryFileSystem.CreateMemory();
        inner.GetFile("/drafts/report.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        await fileSystem.GetDirectory("/drafts").MoveAsync(fileSystem.GetDirectory("/final"));

        Assert.False(inner.GetDirectory("/drafts").Exists);
        Assert.Equal("content", inner.GetFile("/final/report.txt").ReadAllText());
    }

    #endregion

    #region File history

    [Fact]
    public void FileVersions_ForwardToInnerHistory()
    {
        var fileSystem = CreateVersionedProxy(out var inner);
        var innerFile = inner.GetFile("/report.txt");
        innerFile.WriteAllText("first");
        innerFile.WriteAllText("second");

        var version = Assert.Single(fileSystem.GetFile("/report.txt").GetHistoryVersions());

        Assert.Equal("first", version.ReadAllText());
        Assert.True(version.CanRead);
        Assert.True(version.CanWrite);

        version.RefreshInfo();
        Assert.True(version.Exists);

        version.Delete();
        Assert.Empty(fileSystem.GetFile("/report.txt").GetHistoryVersions());
    }

    [Fact]
    public async Task FileVersionsAsync_ForwardToInnerHistoryAsync()
    {
        var fileSystem = CreateVersionedProxy(out var inner);
        var innerFile = inner.GetFile("/report.txt");
        innerFile.WriteAllText("first");
        innerFile.WriteAllText("second");

        var versions = await fileSystem.GetFile("/report.txt").GetHistoryVersionsAsync();
        var version = Assert.Single(versions);

        Assert.Equal("first", await version.ReadAllTextAsync());

        await version.RefreshInfoAsync();
        Assert.True(version.Exists);

        await version.DeleteAsync();
        Assert.Empty(await fileSystem.GetFile("/report.txt").GetHistoryVersionsAsync());
    }

    #endregion

    #region Watchers

    [Fact]
    public void CreateFileWatcher_ForwardsToInnerFileSystem()
    {
        var fileSystem = CreateWatchableProxy(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        using var watcher = file.CreateWatcher();

        Assert.Same(file, watcher.Link);
    }

    [Fact]
    public void CreateDirectoryWatcher_ForwardsToInnerFileSystem()
    {
        var fileSystem = CreateWatchableProxy(out _);
        var directory = fileSystem.GetDirectory("/reports");
        directory.Create();

        using var watcher = directory.CreateWatcher();

        Assert.Same(directory, watcher.Link);
    }

    #endregion

    private static FileSystem CreateVersionedProxy(out FileSystem inner)
    {
        inner = VersioningFileSystemOperations.CreateFileSystem(out _);
        return new FileSystem(new RecordingProxyOperations(inner));
    }
    private static FileSystem CreateWatchableProxy(out FileSystem inner)
    {
        inner = WatchFailingFileSystemOperations.CreateFileSystem(out _);
        return new FileSystem(new RecordingProxyOperations(inner));
    }
    private static FileSystem CreateProxy(FileSystem inner, out RecordingProxyOperations operations)
    {
        operations = new RecordingProxyOperations(inner);
        return new FileSystem(operations);
    }

    private sealed class RecordingProxyOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
    {
        public List<string> Items { get; } = [];

        public FileSystem Inner => System;

        public FileLink ToInner(FileLink link) => ToInnerLink(link);
        public DirectoryLink ToInner(DirectoryLink link) => ToInnerLink(link);


        public override IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
        {
            Items.Add(nameof(WriteFile));
            return base.WriteFile(file, stream, overwrite);
        }
        public override IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
        {
            Items.Add(nameof(CreateDirectory));
            return base.CreateDirectory(directory);
        }
    }
}
