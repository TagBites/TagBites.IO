using TagBites.IO.Systems;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(Path))]
    public class PathTests : UnitTestBase
    {
        private FileSystem LocalWindows { get; } = new(new LocalFileSystemOperations { IsWindows = true });


        [Theory]
        [InlineData("C:")]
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
    }
}
