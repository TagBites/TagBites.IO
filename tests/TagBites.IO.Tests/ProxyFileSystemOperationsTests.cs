using System.IO;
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
        var inner = FileSystem.CreateMemory();
        inner.GetFile("/file.txt").WriteAllText("content");
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal("content", fileSystem.GetFile("/file.txt").ReadAllText());
    }

    [Fact]
    public void Write_ReachesInnerFileSystem()
    {
        var inner = FileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        fileSystem.GetFile("/file.txt").WriteAllText("content");

        Assert.Equal("content", inner.GetFile("/file.txt").ReadAllText());
    }

    [Fact]
    public void GetLinks_ForwardsToInnerFileSystem()
    {
        var inner = FileSystem.CreateMemory();
        inner.GetFile("/a.txt").WriteAllText("a");
        inner.GetFile("/b.txt").WriteAllText("b");
        var fileSystem = CreateProxy(inner, out _);

        var names = fileSystem.GetDirectory("/").GetFiles().Select(x => x.Name).OrderBy(x => x);

        Assert.Equal(["a.txt", "b.txt"], names);
    }

    [Fact]
    public void KindAndName_ComeFromInnerFileSystem()
    {
        var inner = FileSystem.CreateMemory("inner name");
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal(inner.Kind, fileSystem.Kind);
        Assert.Equal("inner name", fileSystem.Name);
    }

    [Fact]
    public void MetadataSupport_ComesFromInnerFileSystem()
    {
        var inner = FileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);

        Assert.Equal(inner.SupportsIsHiddenMetadata, fileSystem.SupportsIsHiddenMetadata);
        Assert.Equal(inner.SupportsIsReadOnlyMetadata, fileSystem.SupportsIsReadOnlyMetadata);
        Assert.Equal(inner.SupportsLastWriteTimeMetadata, fileSystem.SupportsLastWriteTimeMetadata);
    }

    [Fact]
    public void OverriddenMember_InterceptsTheOperation()
    {
        var inner = FileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out var operations);

        fileSystem.GetFile("/file.txt").WriteAllText("content");
        fileSystem.GetDirectory("/directory").Create();

        Assert.Equal(["WriteFile", "CreateDirectory"], operations.Items);
    }

    [Fact]
    public void System_PointsAtTheInnerFileSystem()
    {
        var inner = FileSystem.CreateMemory();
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
        var inner = FileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);
        var file = fileSystem.GetFile("/file.txt");
        file.WriteAllText("content");

        // A proxy can forward or drop a capability, but it cannot add one: history stays off because the inner file system has no history operations, even though ProxyFileSystemOperations implements the interface.
        Assert.Throws<NotSupportedException>(() => file.GetHistoryVersions());
    }

    [Fact]
    public void Watcher_InnerFileSystemWithoutWatcher_FallsBackToTheGenericWatcher()
    {
        var inner = FileSystem.CreateMemory();
        var fileSystem = CreateProxy(inner, out _);
        var file = fileSystem.GetFile("/file.txt");

        using var watcher = file.CreateWatcher();

        Assert.False(fileSystem.SupportsWatcher);
        Assert.NotNull(watcher);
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
