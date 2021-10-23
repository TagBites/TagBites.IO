using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(FileLink))]
    public class FileLinkTests : UnitTestBase
    {
        #region Type

        [Fact]
        public void Type_Valid_CorrectResult()
        {
            var file = GetFile();

            Assert.Equal(FileSystemLinkType.File, file.Type);
        }

        #endregion

        // Info

        #region DirectoryName

        [Fact]
        public void DirectoryName_Valid_CorrectResult()
        {
            var directory = GetDirectory();
            var file = directory.GetFile("Test.txt");

            Assert.Equal(directory.FullName, file.DirectoryName);
        }

        #endregion

        #region NameWithoutExtension

        [Fact]
        public void NameWithoutExtension_Valid_CorrectResult()
        {
            var name = "Test";
            var file = GetDirectory().GetFile($"{name}.txt");

            Assert.Equal(name, file.NameWithoutExtension);
        }

        #endregion

        #region Extension

        [Fact]
        public void Extension_Null_EmptyResult()
        {
            var file = GetDirectory().GetFile("Test");

            Assert.Equal(string.Empty, file.Extension);
        }

        [Fact]
        public void Extension_Valid_CorrectResult()
        {
            var extension = ".txt";
            var file = GetDirectory().GetFile($"Test{extension}");

            Assert.Equal(extension, file.Extension);
        }

        #endregion

        #region Hash

        [Fact]
        public void Hash_NotExisted_CorrectResult()
        {
            var file = GetFile();

            Assert.Equal(FileHash.Empty, file.Hash);
        }

        [Fact]
        public void Hash_Existed_CorrectResult()
        {
            var file = GetExistedFile();

            if (file.Hash.IsEmpty)
                return;

            // TODO check hash by reading file 
        }

        #endregion

        #region Length

        [Fact]
        public void Length_NotExisted_CorrectResult()
        {
            var file = GetFile();

            Assert.Equal(0, file.Length);
        }

        [Fact]
        public void Length_Existed_CorrectResult()
        {
            var file = GetExistedFile();

            Assert.NotEqual(0, file.Length);
        }

        #endregion

        #region ContentPath

        [Fact]
        public void ContentPath_NotExisted_CorrectResult()
        {
            var file = GetFile();

            Assert.Null(file.ContentPath);
        }

        [Fact]
        public void ContentPath_Existed_CorrectResult()
        {
            var example = DefaultFileSystem.GetFile("patrykTest.txt");
            var file = GetExistedFile();

            Assert.NotNull(file.ContentPath);
        }

        #endregion


        #region Read

        [Fact]
        public void Read_NotExisted_ThrowsException()
        {
            var file = GetFile();
            Assert.Throws<FileNotFoundException>(() => file.Read());
        }

        [Fact]
        public void Read_Existed_ThrowsException()
        {
            var file = GetExistedFile();
            var stream = file.Read();

            Assert.True(stream.CanRead);
            Assert.False(stream.CanWrite);
        }

        #endregion

        #region ReadAsync

        [Fact]
        public async Task ReadAsync_NotExisted_ThrowsException()
        {
            var file = GetFile();
            await Assert.ThrowsAsync<FileNotFoundException>(() => file.ReadAsync());
        }

        [Fact]
        public async Task ReadAsync_Existed_ThrowsException()
        {
            var file = GetExistedFile();
            var stream = await file.ReadAsync();

            Assert.True(stream.CanRead);
            // Assert.False(stream.CanWrite);
        }

        #endregion

        #region Write

        [Fact]
        public void Write_NullStream_ThrowException()
        {
            var file = GetFile();
            Assert.Throws<ArgumentNullException>(() => file.Write(null));
        }

        [Fact]
        public void Write_ReadonlyStream_ThrowException()
        {
            if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
                return;

            var file = GetFile();
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes("test"), false);

            Assert.Throws<Exception>(() => file.Write(ms));
        }

        [Fact]
        public void Write_ReadonlyFile_ThrowException()
        {
            if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
                return;

            var file = GetExistedFile();
            file.UpdateMetadata(new FileSystemLinkMetadata() { IsReadOnly = true });
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes("test"));

            if (file.IsReadOnly)
                Assert.Throws<IOException>(() => file.Write(ms));
        }

        [Fact]
        public void Write_EmptyContent_CorrectResult()
        {
            var file = GetFile();
            using var ms = new MemoryStream(new byte[0]);
            file.Write(ms);
            var result = file.ReadAllText();

            Assert.Equal(String.Empty, result);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Write_CorrectResult(bool exists)
        {
            var file = exists ? GetExistedFile() : GetFile();
            var text = "test";
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(text));
            file.Write(ms);

            var result = file.ReadAllText(Encoding.UTF8);

            Assert.True(file.Exists);
            Assert.Equal(text, result);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void OpenWrite_CorrectResult(bool exists)
        {
            var file = exists ? GetExistedFile() : GetFile();
            var text = "test";

            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(text)))
            using (var ws = file.OpenWrite())
                ms.CopyTo(ws);

            var result = file.ReadAllText(Encoding.UTF8);

            Assert.True(file.Exists);
            Assert.Equal(text, result);
        }

        #endregion

        #region WriteAsync

        [Fact]
        public async Task WriteAsync_NullStream_ThrowException()
        {
            var file = GetFile();
            await Assert.ThrowsAsync<ArgumentNullException>(() => file.WriteAsync(null));
        }

        //[Fact]
        //public async Task WriteAsync_ReadonlyStream_ThrowException()
        //{
        //    var file = GetFile();
        //    await using var ms = new MemoryStream(Encoding.UTF8.GetBytes("test"), false);

        //    await Assert.ThrowsAsync<Exception>(() => file.WriteAsync(ms));
        //}

        [Fact]
        public async Task WriteAsync_ReadonlyFile_ThrowException()
        {
            if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
                return;

            var file = GetExistedFile();
            await file.UpdateMetadataAsync(new FileSystemLinkMetadata() { IsReadOnly = true });
            await using var ms = new MemoryStream(Encoding.UTF8.GetBytes("test"));

            if (file.IsReadOnly)
                await Assert.ThrowsAsync<IOException>(() => file.WriteAsync(ms));
        }

        [Fact]
        public async Task WriteAsync_EmptyContent_CorrectResult()
        {
            var file = GetFile();
            await using var ms = new MemoryStream(new byte[0]);
            await file.WriteAsync(ms);
            var result = await file.ReadAllTextAsync();

            Assert.Equal(String.Empty, result);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task WriteAsync_CorrectResult(bool exists)
        {
            var file = exists ? GetExistedFile() : GetFile();
            var text = "test";
            await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(text));
            await file.WriteAsync(ms);

            var result = await file.ReadAllTextAsync(Encoding.UTF8);

            Assert.True(file.Exists);
            Assert.Equal(text, result);
        }

        #endregion

        // GetHistoryVersions
        // GetHistoryVersionsAsync
        // GetHistoryVersions
        // GetHistoryVersionsAsync

        #region HasEqualContent

        [Fact]
        public void HasEqualContent_NotExisted_ThrowsException()
        {
            var file = GetFile();
            Assert.Throws<FileNotFoundException>(() => file.HasEqualContent(file));
        }

        [Fact]
        public void HasEqualContent_OtherNull_ThrowsException()
        {
            var file = GetFile();
            Assert.Throws<NullReferenceException>(() => file.HasEqualContent(null));
        }

        [Fact]
        public void HasEqualContent_Same_CorrectResult()
        {
            var file = GetExistedFile();
            var result = file.HasEqualContent(file);

            Assert.True(result);
        }

        [Fact]
        public void HasEqualContent_OtherSameContent_CorrectResult()
        {
            var file = GetExistedFile();
            file.WriteAllText("test");

            var other = GetExistedFile();
            other.WriteAllText("test");
            var result = file.HasEqualContent(other);

            Assert.True(result);
        }

        [Fact]
        public void HasEqualContent_OtherContent_CorrectResult()
        {
            var file = GetExistedFile();
            file.WriteAllText("test1");

            var other = GetExistedFile();
            other.WriteAllText("test2");
            var result = file.HasEqualContent(other);

            Assert.False(result);
        }

        #endregion

        #region HasEqualContentAsync

        [Fact]
        public async Task HasEqualContentAsync_NotExisted_ThrowsException()
        {
            var file = GetFile();
            await Assert.ThrowsAsync<FileNotFoundException>(() => file.HasEqualContentAsync(file));
        }

        [Fact]
        public async Task HasEqualContentAsync_OtherNull_ThrowsException()
        {
            var file = GetFile();
            await Assert.ThrowsAsync<NullReferenceException>(() => file.HasEqualContentAsync(null));
        }

        [Fact]
        public async Task HasEqualContentAsync_Same_CorrectResult()
        {
            var file = GetExistedFile();
            var result = await file.HasEqualContentAsync(file);

            Assert.True(result);
        }

        [Fact]
        public async Task HasEqualContentAsync_OtherSameContent_CorrectResult()
        {
            var file = GetExistedFile();
            await file.WriteAllTextAsync("test");

            var other = GetExistedFile();
            await other.WriteAllTextAsync("test");
            var result = await file.HasEqualContentAsync(other);

            Assert.True(result);
        }

        [Fact]
        public async Task HasEqualContentAsync_OtherContent_CorrectResult()
        {
            var file = GetExistedFile();
            await file.WriteAllTextAsync("test1");

            var other = GetExistedFile();
            await other.WriteAllTextAsync("test2");
            var result = await file.HasEqualContentAsync(other);

            Assert.False(result);
        }

        #endregion
    }
}
