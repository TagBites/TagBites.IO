using System;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(FileSystem))]
    public class FileSystemTests : UnitTestBase
    {
        #region GetExistingLink

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void GetExisting_NullOrEmptyRelativeFullName_ReturnNull(string relativeName)
        {
            Assert.Throws<ArgumentException>(() => FileSystem.Local.GetExisting(relativeName));
        }

        [Fact]
        public void GetExisting_NonExistent_ReturnNull()
        {
            var result = FileSystem.Local.GetExisting("test");

            Assert.Null(result);
        }

        #endregion

        #region GetFile

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        //[InlineData(".")]
        public void GetFile_NullEmptyFullName_ThrowsException(string fullName)
        {
            Assert.Throws<ArgumentException>(() => FileSystem.Local.GetFile(fullName));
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
        public void GetDirectory_NullEmptyFullName_ThrowsException(string fullName)
        {
            Assert.Throws<ArgumentException>(() => FileSystem.Local.GetDirectory(fullName));
        }

        [Fact]
        public void GetDirectory_CorrectResult()
        {
            var directory = FileSystem.Local.GetDirectory("test");

            Assert.NotNull(directory);
        }

        #endregion
    }
}
