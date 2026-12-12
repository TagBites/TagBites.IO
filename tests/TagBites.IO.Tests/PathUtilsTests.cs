using TagBites.IO.Systems;
using TagBites.Utils;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(PathUtils))]
public class PathUtilsTests
{
    #region Combine

    [Theory]
    [InlineData("a", "b", "a/b")]
    [InlineData("a/", "b", "a/b")]
    [InlineData("/a", "b", "/a/b")]
    public void Combine_TwoSegments_CorrectResult(string path1, string path2, string expected)
    {
        Assert.Equal(expected, PathUtils.Combine(path1, path2));
    }

    [Fact]
    public void Combine_EmptySecondPath_ReturnsFirstPath()
    {
        Assert.Equal("a", PathUtils.Combine("a", ""));
    }

    [Fact]
    public void Combine_EmptyFirstPath_ReturnsSecondPath()
    {
        Assert.Equal("b", PathUtils.Combine("", "b"));
    }

    [Fact]
    public void Combine_FirstPathEndsWithColon_InsertsSeparator()
    {
        Assert.Equal("exports/2026:/report.txt", PathUtils.Combine("exports/2026:", "report.txt"));
    }

    #endregion

    #region IsParentDirectory

    [Theory]
    [InlineData("/a", "/a/b")]
    [InlineData("/a/", "/a/b")]
    [InlineData("/a", "/a")]
    public void IsParentDirectory_Valid_TrueResult(string directory, string fullName)
    {
        Assert.True(PathUtils.IsParentDirectory(directory, fullName, '/'));
    }

    [Theory]
    [InlineData("/a", "/ab")]
    [InlineData("/a", "/b")]
    [InlineData("/a/b", "/a")]
    public void IsParentDirectory_NotParent_FalseResult(string directory, string fullName)
    {
        Assert.False(PathUtils.IsParentDirectory(directory, fullName, '/'));
    }

    #endregion

    #region GetFileName

    [Theory]
    [InlineData("/a/b/file.txt", "file.txt")]
    [InlineData("file.txt", "file.txt")]
    public void GetFileName_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.GetFileName(path));
    }

    [Theory]
    [InlineData("/a/b:c/report:2026.txt", "report:2026.txt")]
    [InlineData("report:2026.txt", "report:2026.txt")]
    public void GetFileName_ColonInName_KeepsWholeName(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.GetFileName(path));
    }

    #endregion

    #region GetFileNameWithoutExtension

    [Theory]
    [InlineData("/a/b/file.txt", "file")]
    [InlineData("file", "file")]
    [InlineData("/a/b/file", "file")]
    public void GetFileNameWithoutExtension_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.GetFileNameWithoutExtension(path));
    }

    #endregion

    #region GetExtension

    [Theory]
    [InlineData("/a/b/file.txt", ".txt")]
    [InlineData("/a/b/file.tar.gz", ".gz")]
    public void GetExtension_HasExtension_CorrectResult(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.GetExtension(path));
    }

    [Theory]
    [InlineData("/a/b/file")]
    [InlineData("/a.b/file")] // the dot is in a directory segment, not the file name
    public void GetExtension_NoExtension_NullResult(string path)
    {
        Assert.Null(PathUtils.GetExtension(path));
    }

    #endregion

    #region GetLastDirectorySeparator

    [Theory]
    [InlineData("a/b", 1)]
    [InlineData("a", -1)]
    [InlineData("", -1)]
    public void GetLastDirectorySeparator_CorrectResult(string path, int expected)
    {
        Assert.Equal(expected, PathUtils.GetLastDirectorySeparator(path));
    }

    [Theory]
    [InlineData("a/b:c/d.txt", 5)]
    [InlineData("report:2026.txt", -1)]
    public void GetLastDirectorySeparator_VolumeSeparatorNotAccepted_IsPartOfName(string path, int expected)
    {
        Assert.Equal(expected, PathUtils.GetLastDirectorySeparator(path));
    }

    #endregion

    #region CorrectSeparators

    [Theory]
    [InlineData("a\\b\\c", "a/b/c")]
    [InlineData("a/b/c", "a/b/c")]
    [InlineData("a\\b/c", "a/b/c")]
    [InlineData("a//b", "a/b")]
    [InlineData("a\\\\b", "a/b")]
    [InlineData("a///b", "a/b")]
    [InlineData("a/b/", "a/b")]
    [InlineData("/a", "/a")]
    [InlineData("//a", "/a")]
    public void CorrectSeparators_UnifiesAndCollapses(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.CorrectSeparators(path, '/'));
    }

    [Theory]
    [InlineData("exports/2026:", "exports/2026:")]
    [InlineData("exports/2026:/", "exports/2026:")]
    public void CorrectSeparators_NameEndsWithColon_HasNoTrailingSeparator(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.CorrectSeparators(path, '/'));
    }

    [Theory]
    [InlineData("\\\\server\\share", "\\\\server\\share")]
    [InlineData("//server/share", "\\\\server\\share")]
    public void CorrectSeparators_AcceptNetworkPath_KeepsLeadingDoubleSeparator(string path, string expected)
    {
        Assert.Equal(expected, PathUtils.CorrectSeparators(path, '\\', true));
    }

    [Fact]
    public void CorrectSeparators_NetworkPathNotAccepted_CollapsesLeadingSeparators()
    {
        Assert.Equal("\\server\\share", PathUtils.CorrectSeparators("\\\\server\\share", '\\'));
    }

    #endregion

    #region Argument validation

    [Theory]
    [InlineData("name")]
    [InlineData("a/b")]
    [InlineData("a b")]
    public void ArgumentIsValidDirectoryName_Valid_DoesNotThrow(string value)
    {
        PathUtils.ArgumentIsValidDirectoryName(value, nameof(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a\0b")]
    public void ArgumentIsValidDirectoryName_Invalid_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => PathUtils.ArgumentIsValidDirectoryName(value, "directoryName"));
        Assert.Equal("directoryName", exception.ParamName);
    }

    [Theory]
    [InlineData("file.txt")]
    [InlineData("file")]
    [InlineData("report:2026.txt")]
    [InlineData("a*b?c<d>|\".txt")]
    public void ArgumentIsValidFileName_Valid_DoesNotThrow(string value)
    {
        PathUtils.ArgumentIsValidFileName(value, nameof(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a/b.txt")]
    [InlineData("a\\b.txt")]
    [InlineData("a\0b.txt")]
    public void ArgumentIsValidFileName_Invalid_ThrowsArgumentException(string value)
    {
        // A file name must be a single segment, so a separator makes it invalid even though the same text is a valid path.
        var exception = Assert.Throws<ArgumentException>(() => PathUtils.ArgumentIsValidFileName(value, "fileName"));
        Assert.Equal("fileName", exception.ParamName);
    }

    [Theory]
    [InlineData("file.txt")]
    [InlineData("a/b/file.txt")]
    [InlineData("a\\b\\file.txt")]
    [InlineData("a:b/c|d/report:2026.txt")]
    public void ArgumentIsValidFullFileName_Valid_DoesNotThrow(string value)
    {
        PathUtils.ArgumentIsValidFullFileName(value, nameof(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a/")]
    [InlineData("a\0b/file.txt")]
    public void ArgumentIsValidFullFileName_Invalid_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => PathUtils.ArgumentIsValidFullFileName(value, "fullFileName"));
        Assert.Equal("fullFileName", exception.ParamName);
    }

    #endregion
}
