using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemFlags))]
public class FileSystemFlagsTests
{
    [Fact]
    public void Write_DefaultFlags_CreatesMissingParentDirectory()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(default, out var operations);

        fileSystem.GetFile("/parent/file.txt").WriteAllText("content");

        Assert.Contains("CreateDirectory", operations.Items);
        Assert.True(fileSystem.GetDirectory("/parent").Exists);
    }

    [Fact]
    public void Write_DirectoryAsPrefix_DoesNotCreateParentDirectory()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemFlags.IsDirectoryAsPrefix, out var operations);

        fileSystem.GetFile("/parent/file.txt").WriteAllText("content");

        // Object storages simulate directories as key prefixes, so writing a key must not create anything for the prefix itself.
        Assert.DoesNotContain("CreateDirectory", operations.Items);
        Assert.Equal("content", fileSystem.GetFile("/parent/file.txt").ReadAllText());
    }

    [Fact]
    public async Task WriteAsync_DirectoryAsPrefix_DoesNotCreateParentDirectoryAsync()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemFlags.IsDirectoryAsPrefix, out var operations);

        await fileSystem.GetFile("/parent/file.txt").WriteAllTextAsync("content");

        Assert.DoesNotContain("CreateDirectory", operations.Items);
        Assert.Equal("content", await fileSystem.GetFile("/parent/file.txt").ReadAllTextAsync());
    }

    [Fact]
    public void Delete_DirectoryAsPrefix_RemovesOnlyTheFile()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemFlags.IsDirectoryAsPrefix, out var operations);
        var file = fileSystem.GetFile("/parent/file.txt");
        file.WriteAllText("content");
        operations.Items.Clear();

        file.Delete();

        Assert.Equal(["DeleteFile"], operations.Items);
        Assert.False(file.Exists);
    }

    [Fact]
    public void CreateDirectory_DirectoryAsPrefix_DoesNotCreateAncestors()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemFlags.IsDirectoryAsPrefix, out var operations);

        fileSystem.GetDirectory("/a/b/c").Create();

        Assert.Equal(["CreateDirectory"], operations.Items);
    }

    [Fact]
    public void CreateDirectory_DefaultFlags_CreatesEveryAncestor()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(default, out var operations);

        fileSystem.GetDirectory("/a/b/c").Create();

        // Without the flag the file system walks up and asks for every missing ancestor, not only the leaf.
        Assert.Equal(3, operations.Items.Count(x => x == "CreateDirectory"));
    }
}
