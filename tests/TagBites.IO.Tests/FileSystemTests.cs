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
        var directory = FileSystem.Local.GetFile("test");

        Assert.NotNull(directory);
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

        Assert.NotNull(directory);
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
}
