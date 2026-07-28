using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystem.ListingOptions))]
public class ListingOptionsTests
{
    [Fact]
    public void Recursive_ProviderDoesNotHandleIt_FileSystemDescendsIntoEveryDirectory()
    {
        var fileSystem = CreateFileSystem(out var operations);

        var files = fileSystem.GetDirectory("/").GetFiles(null, true);

        Assert.Equal(3, files.Count);
        Assert.Equal(["/", "/a", "/a/b"], operations.ListedDirectories.OrderBy(x => x));
    }

    [Fact]
    public void Recursive_ProviderHandlesIt_FileSystemListsOnlyTheRoot()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.HandleRecursion = true;

        var files = fileSystem.GetDirectory("/").GetFiles(null, true);

        // Setting RecursiveHandled tells the file system the provider already returned the whole subtree, so it must not walk into the children itself.
        Assert.Equal(3, files.Count);
        Assert.Equal(["/"], operations.ListedDirectories);
    }

    [Fact]
    public void Recursive_NotRequested_OptionIsFalseAndOnlyDirectChildrenAreReturned()
    {
        var fileSystem = CreateFileSystem(out var operations);

        var files = fileSystem.GetDirectory("/").GetFiles();

        Assert.Single(files);
        Assert.False(operations.LastOptions!.Recursive);
    }

    [Fact]
    public void SearchPattern_ProviderDoesNotHandleIt_FileSystemFiltersTheResult()
    {
        var fileSystem = CreateFileSystem(out var operations);

        var files = fileSystem.GetDirectory("/").GetFiles("*.log", true);

        Assert.Single(files);
        Assert.Equal("deep.log", files[0].Name);
        Assert.False(operations.LastOptions!.SearchPatternHandled);
    }

    [Fact]
    public void SearchPattern_ProviderHandlesIt_FileSystemTrustsTheResult()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.HandleSearchPattern = true;

        var files = fileSystem.GetDirectory("/").GetFiles("*.log", true);

        // The provider claims it applied the pattern but returned everything, and the file system does not filter again.
        Assert.Equal(3, files.Count);
    }

    [Fact]
    public void SearchPattern_Requested_IsPassedToTheProvider()
    {
        var fileSystem = CreateFileSystem(out var operations);

        fileSystem.GetDirectory("/").GetFiles("*.txt");

        Assert.Equal("*.txt", operations.LastOptions!.SearchPattern);
        Assert.True(operations.LastOptions.HasSearchPattern);
    }

    [Fact]
    public void SearchPattern_NotRequested_HasSearchPatternIsFalse()
    {
        var fileSystem = CreateFileSystem(out var operations);

        fileSystem.GetDirectory("/").GetFiles();

        Assert.False(operations.LastOptions!.HasSearchPattern);
    }

    [Fact]
    public void SearchForFiles_GetFiles_IsSetAndDirectoriesAreNot()
    {
        var fileSystem = CreateFileSystem(out var operations);

        fileSystem.GetDirectory("/").GetFiles();

        Assert.True(operations.LastOptions!.SearchForFiles);
        Assert.False(operations.LastOptions.SearchForDirectories);
    }

    [Fact]
    public void SearchForDirectories_GetDirectories_IsSetAndFilesAreNot()
    {
        var fileSystem = CreateFileSystem(out var operations);

        fileSystem.GetDirectory("/").GetDirectories();

        Assert.True(operations.LastOptions!.SearchForDirectories);
        Assert.False(operations.LastOptions.SearchForFiles);
    }

    [Fact]
    public void SearchFlags_GetLinks_BothAreSet()
    {
        var fileSystem = CreateFileSystem(out var operations);

        fileSystem.GetDirectory("/").GetLinks();

        Assert.True(operations.LastOptions!.SearchForFiles);
        Assert.True(operations.LastOptions.SearchForDirectories);
    }

    private static FileSystem CreateFileSystem(out PrefixFileSystemOperations operations)
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemFlags.IsDirectoryAsPrefix, out operations);

        fileSystem.GetFile("/root.txt").WriteAllText("root");
        fileSystem.GetFile("/a/nested.txt").WriteAllText("nested");
        fileSystem.GetFile("/a/b/deep.log").WriteAllText("deep");

        operations.ListedDirectories.Clear();
        operations.Items.Clear();

        return fileSystem;
    }
}
