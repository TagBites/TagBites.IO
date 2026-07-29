using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystem))]
public class FileSystemTests
{
    #region GetExistingLink

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void GetExisting_NullOrEmptyRelativeFullName_ReturnNull(string? relativeName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetExisting(relativeName!));
    }

    [Fact]
    public void GetExisting_NonExistent_ReturnNull()
    {
        var result = FileSystem.Local.GetExisting("test");

        Assert.Null(result);
    }

    [Fact]
    public void GetExisting_ExistingFile_ReturnsFileLink()
    {
        var fileSystem = FileSystem.CreateMemory();
        fileSystem.GetFile("test.txt").WriteAllText("content");

        var result = fileSystem.GetExisting("test.txt");

        Assert.IsType<FileLink>(result);
        Assert.Equal(FileSystemLinkType.File, result.Type);
    }

    [Fact]
    public void GetExisting_ExistingDirectory_ReturnsDirectoryLink()
    {
        var fileSystem = FileSystem.CreateMemory();
        fileSystem.GetDirectory("test").Create();

        var result = fileSystem.GetExisting("test");

        Assert.IsType<DirectoryLink>(result);
        Assert.Equal(FileSystemLinkType.Directory, result.Type);
    }

    #endregion

    #region GetFile

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    //[InlineData(".")]
    public void GetFile_NullEmptyFullName_ThrowsException(string? fullName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetFile(fullName!));
    }

    [Fact]
    public void GetFile_CorrectResult()
    {
        var file = FileSystem.Local.GetFile("test");

        Assert.Equal("test", file.Name);
        Assert.Equal(FileSystemLinkType.File, file.Type);
        Assert.Same(FileSystem.Local, file.FileSystem);
    }

    #endregion

    #region GetDirectory

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    //[InlineData(".")]
    public void GetDirectory_NullEmptyFullName_ThrowsException(string? fullName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetDirectory(fullName!));
    }

    [Fact]
    public void GetDirectory_CorrectResult()
    {
        var directory = FileSystem.Local.GetDirectory("test");

        Assert.Equal("test", directory.Name);
        Assert.Equal(FileSystemLinkType.Directory, directory.Type);
        Assert.Same(FileSystem.Local, directory.FileSystem);
    }

    #endregion

    #region CreateMemory

    [Fact]
    public void CreateMemory_Default_HasMemoryKindAndNullName()
    {
        var fileSystem = FileSystem.CreateMemory();

        Assert.Equal(KnowFileSystemKind.Memory, fileSystem.Kind);
        Assert.Null(fileSystem.Name);
    }

    [Fact]
    public void CreateMemory_WithName_ExposesName()
    {
        var fileSystem = FileSystem.CreateMemory("my-fs");

        Assert.Equal("my-fs", fileSystem.Name);
    }

    [Fact]
    public void CreateMemory_TwoInstances_AreIsolatedFromEachOther()
    {
        var first = FileSystem.CreateMemory();
        var second = FileSystem.CreateMemory();

        first.GetFile("a.txt").WriteAllText("content");

        Assert.True(first.GetFile("a.txt").Exists);
        Assert.False(second.GetFile("a.txt").Exists);
    }

    #endregion

    #region Capabilities

    [Fact]
    public void Memory_ReportsItsCapabilities()
    {
        var fileSystem = FileSystem.CreateMemory();

        Assert.True(fileSystem.SupportsWriteOperations);
        Assert.True(fileSystem.SupportsSyncOperations);
        Assert.True(fileSystem.SupportsPermissions);
        Assert.False(fileSystem.SupportsWatcher);
    }

    [Fact]
    public void Local_ReportsItsCapabilities()
    {
        Assert.True(FileSystem.Local.SupportsWriteOperations);
        Assert.True(FileSystem.Local.SupportsSyncOperations);
        Assert.True(FileSystem.Local.SupportsWatcher);
    }

    [Fact]
    public void Memory_ReportsMetadataSupport()
    {
        var fileSystem = FileSystem.CreateMemory();

        Assert.True(fileSystem.SupportsIsHiddenMetadata);
        Assert.True(fileSystem.SupportsIsReadOnlyMetadata);
        Assert.True(fileSystem.SupportsLastWriteTimeMetadata);
    }

    [Fact]
    public void Kind_Memory_IsTheWellKnownValue()
    {
        Assert.Equal(KnowFileSystemKind.Memory, FileSystem.CreateMemory().Kind);
        Assert.Equal(KnowFileSystemKind.Local, FileSystem.Local.Kind);
    }

    [Fact]
    public void Name_CreateMemory_IsTheGivenName()
    {
        Assert.Equal("named", FileSystem.CreateMemory("named").Name);
        Assert.Null(FileSystem.CreateMemory().Name);
    }

    #endregion
}
