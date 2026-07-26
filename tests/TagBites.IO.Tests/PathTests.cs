using TagBites.IO.Systems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(Path))]
public class PathTests
{
    private FileSystem LocalWindows { get; } = new(new LocalFileSystemOperations { IsWindows = true });


    [Theory]
    [InlineData("C:\\")]
    [InlineData("\\\\server\\share")]
    public void DirectoryLink_Parent_Null(string path)
    {
        var link = LocalWindows.GetDirectory(path);
        Assert.Equal(path, link.FullName);
        Assert.Null(link.Parent);
    }

    [Theory]
    [InlineData("C:\\")]
    [InlineData("\\\\server\\share")]
    public void GetDirectoryName_Null(string path)
    {
        Assert.Null(LocalWindows.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("C:\\folder\\file.txt", "C:\\folder")]
    [InlineData("C:\\folder\\sub", "C:\\folder")]
    [InlineData("C:\\folder", "C:\\")]
    public void GetDirectoryName_WindowsPath(string path, string expected)
    {
        Assert.Equal(expected, LocalWindows.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("\\\\server\\share\\folder", "\\\\server\\share")]
    [InlineData("\\\\server\\share\\folder\\sub", "\\\\server\\share\\folder")]
    public void GetDirectoryName_UncPath(string path, string expected)
    {
        Assert.Equal(expected, LocalWindows.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("folder\\file.txt", "folder")]
    [InlineData("folder\\sub", "folder")]
    public void GetDirectoryName_RelativePath(string path, string expected)
    {
        Assert.Equal(expected, LocalWindows.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("file.txt")]
    [InlineData("folder")]
    public void GetDirectoryName_RelativeRoot(string path)
    {
        Assert.Null(LocalWindows.GetDirectoryName(path));
    }

    [Fact]
    public void GetDirectoryName_Empty_ReturnsNull()
    {
        Assert.Null(LocalWindows.GetDirectoryName(string.Empty));
    }

    #region Combine

    [Theory]
    [InlineData("a", "b", "a/b")]
    [InlineData("a/", "b", "a/b")]
    [InlineData("/a", "b", "/a/b")]
    public void Combine_TwoSegments_CorrectResult(string path1, string path2, string expected)
    {
        Assert.Equal(expected, Path.Combine(path1, path2, '/'));
    }

    [Fact]
    public void Combine_EmptySecondPath_ReturnsFirstPath()
    {
        Assert.Equal("a", Path.Combine("a", "", '/'));
    }

    [Fact]
    public void Combine_EmptyFirstPath_ReturnsSecondPath()
    {
        Assert.Equal("b", Path.Combine("", "b", '/'));
    }

    #endregion

    #region IsParentDirectory

    [Theory]
    [InlineData("/a", "/a/b")]
    [InlineData("/a/", "/a/b")]
    [InlineData("/a", "/a")]
    public void IsParentDirectory_Valid_TrueResult(string directory, string fullName)
    {
        Assert.True(Path.IsParentDirectory(directory, fullName, '/'));
    }

    [Theory]
    [InlineData("/a", "/ab")]
    [InlineData("/a", "/b")]
    [InlineData("/a/b", "/a")]
    public void IsParentDirectory_NotParent_FalseResult(string directory, string fullName)
    {
        Assert.False(Path.IsParentDirectory(directory, fullName, '/'));
    }

    #endregion

    #region GetFileName

    [Theory]
    [InlineData("/a/b/file.txt", "file.txt")]
    [InlineData("file.txt", "file.txt")]
    public void GetFileName_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, Path.GetFileName(path));
    }

    #endregion

    #region GetFileNameWithoutExtension

    [Theory]
    [InlineData("/a/b/file.txt", "file")]
    [InlineData("file", "file")]
    [InlineData("/a/b/file", "file")]
    public void GetFileNameWithoutExtension_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, Path.GetFileNameWithoutExtension(path));
    }

    #endregion

    #region GetExtension

    [Theory]
    [InlineData("/a/b/file.txt", ".txt")]
    [InlineData("/a/b/file.tar.gz", ".gz")]
    public void GetExtension_HasExtension_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, Path.GetExtension(path));
    }

    [Theory]
    [InlineData("/a/b/file")]
    [InlineData("/a.b/file")] // the dot is in a directory segment, not the file name
    public void GetExtension_NoExtension_NullResult(string path)
    {
        Assert.Null(Path.GetExtension(path));
    }

    #endregion

    #region GetLastDirectorySeparator

    [Theory]
    [InlineData("a/b", 1)]
    [InlineData("a", -1)]
    [InlineData("", -1)]
    public void GetLastDirectorySeparator_CorrectResult(string path, int expected)
    {
        Assert.Equal(expected, Path.GetLastDirectorySeparator(path));
    }

    #endregion
}
