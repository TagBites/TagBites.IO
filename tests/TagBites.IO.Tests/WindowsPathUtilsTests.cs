using TagBites.IO.Systems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(WindowsPathUtils))]
public class WindowsPathUtilsTests
{
    [Theory]
    [InlineData("a/b/c", "a\\b\\c")]
    [InlineData("C:/", "C:\\")]
    [InlineData("C:\\a\\", "C:\\a")]
    [InlineData("C:", "C:\\")]
    [InlineData("C:reports/", "C:reports")]
    [InlineData(@"\\?\C:", @"\\?\C:\")]
    [InlineData("//fileserver/reports/", @"\\fileserver\reports")]
    public void CorrectPath_KeepsDriveRootSeparator(string path, string expected)
    {
        // A trailing separator is trimmed everywhere except right after a drive letter, where it is part of the root.
        Assert.Equal(expected, WindowsPathUtils.CorrectPath(path, '\\'));
    }

    [Theory]
    [InlineData(@"\\fileserver.corp.\reports\notes.txt")]
    [InlineData(@"\\fileserver\reports.\2026\notes.txt")]
    public void DemandStorableName_ServerOrShareEndsWithDot_IsAccepted(string fullName)
    {
        WindowsPathUtils.DemandStorableName(fullName);
    }

    [Theory]
    [InlineData(@"\\fileserver.corp.\reports\notes.txt.")]
    [InlineData(@"\\fileserver\reports\2026.\notes.txt")]
    [InlineData(@"C:\2026.\notes.txt")]
    [InlineData(@"\\.\C:\2026.\notes.txt")]
    public void DemandStorableName_NameEndsWithDot_ThrowsIOException(string fullName)
    {
        Assert.Throws<IOException>(() => WindowsPathUtils.DemandStorableName(fullName));
    }

    [Theory]
    [InlineData(@"C:\reports", "notes.txt", true)]
    [InlineData(@"C:\reports", @"2026\notes.txt", true)]
    [InlineData(@"C:\reports", "..", true)]
    [InlineData(@"C:\reports", "notes.txt:hidden", false)]
    [InlineData(@"C:\reports", "notes.txt.", false)]
    [InlineData(@"C:\reports", "notes.txt..", false)]
    [InlineData(@"C:\reports", "notes.txt ", false)]
    [InlineData(@"C:\reports", @"2026.\notes.txt", false)]
    [InlineData(@"\\?\C:\reports", "notes.txt.", true)]
    [InlineData(@"\\?\C:\reports", "notes.txt:hidden", false)]
    public void IsValidRelativePath_VariousNames_RejectsNamesThatWindowsChanges(string fullName, string relativePath, bool expected)
    {
        Assert.Equal(expected, WindowsPathUtils.IsValidRelativePath(fullName, relativePath));
    }

    [Theory]
    [InlineData("C:", "notes.txt", "C:notes.txt")]
    [InlineData(@"C:\", "notes.txt", @"C:\notes.txt")]
    [InlineData(@"C:\reports", "notes.txt", @"C:\reports\notes.txt")]
    [InlineData("", "notes.txt", "notes.txt")]
    [InlineData("C:", "", "C:")]
    public void Combine_VariousPaths_KeepsDriveRelativePath(string path, string name, string expected)
    {
        Assert.Equal(expected, WindowsPathUtils.Combine(path, name, '\\'));
    }

    [Theory]
    [InlineData("notes.txt", "notes.txt")]
    [InlineData(@"C:\reports\notes.txt", "notes.txt")]
    [InlineData("C:/reports/notes.txt", "notes.txt")]
    [InlineData("C:notes.txt", "notes.txt")]
    public void GetFileName_VariousPaths_ReturnsLastSegment(string path, string expected)
    {
        Assert.Equal(expected, WindowsPathUtils.GetFileName(path));
    }

    [Theory]
    [InlineData(@"C:\reports\notes.txt", @"C:\reports")]
    [InlineData(@"C:\reports", @"C:\")]
    [InlineData(@"C:\", null)]
    [InlineData("C:notes.txt", null)]
    [InlineData("notes.txt", null)]
    [InlineData(@"reports\notes.txt", "reports")]
    [InlineData(@"a\notes.txt", "a")]
    [InlineData(@"ab\notes.txt", "ab")]
    [InlineData(@"\notes.txt", @"\")]
    [InlineData(@"\", null)]
    [InlineData(@"\\fileserver\reports\notes.txt", @"\\fileserver\reports")]
    [InlineData(@"\\fileserver\reports", null)]
    public void GetDirectoryName_VariousPaths_StopsAtTheRoot(string path, string? expected)
    {
        Assert.Equal(expected, WindowsPathUtils.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("C:", 1)]
    [InlineData("C:\\folder", 2)]
    public void GetLastDirectorySeparator_VolumeSeparatorAccepted_CountsAsSeparator(string path, int expected)
    {
        Assert.Equal(expected, WindowsPathUtils.GetLastDirectorySeparator(path));
    }
}
