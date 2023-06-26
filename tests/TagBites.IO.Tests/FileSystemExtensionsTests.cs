using System.IO;
using System.Text;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(FileSystemExtensions))]
    public class FileSystemExtensionsTests : UnitTestBase
    {
        public static object[][] Encodings { get; } =
        {
            new object[]{ Encoding.ASCII },
            new object[]{ Encoding.BigEndianUnicode },
            new object[]{ Encoding.Default },
            new object[]{ Encoding.Unicode },
            new object[]{ Encoding.UTF32 },
            new object[]{ Encoding.UTF7 },
            new object[]{ Encoding.UTF8 }
        };

        #region ReadAllBytesAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllText))]
        public void ReadAllBytes_DefaultEncoding_CorrectResult()
        {
            var content = Encoding.UTF8.GetBytes("test content \n test content");
            var directory = GetDirectory();
            var file = directory.GetFile("test.txt");
            using var stream = new MemoryStream(content);
            file.Write(stream);
            var readContent = file.ReadAllBytes();

            Assert.Equal(content, readContent);
        }

        #endregion

        #region ReadAllBytesAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllText))]
        public async Task ReadAllBytesAsync_DefaultEncoding_CorrectResult()
        {
            var content = Encoding.UTF8.GetBytes("test content \n test content");
            var directory = GetDirectory();
            var file = await directory.GetFileAsync("test.txt");
            using var stream = new MemoryStream(content);
            await file.WriteAsync(stream);
            var readContent = await file.ReadAllBytesAsync();

            Assert.Equal(content, readContent);
        }

        #endregion

        #region WriteAllText

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllText))]
        public void WriteAllText_DefaultEncoding_CorrectResult()
        {
            var content = "test content \n test content";
            var directory = GetDirectory();
            var file = directory.GetFile("test.txt");
            file.WriteAllText(content);
            var readContent = file.ReadAllText();

            Assert.Equal(content, readContent);
        }

        [Theory]
        [MemberData(nameof(Encodings))]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllText))]
        public void WriteAllText_Encoding_CorrectResult(Encoding encoding)
        {
            var content = "test content \n test content";
            var directory = GetDirectory();
            var file = directory.GetFile("test.txt");
            file.WriteAllText(content, encoding);
            var readContent = file.ReadAllText(encoding);

            Assert.Equal(content, readContent);
        }

        #endregion

        #region WriteAllTextAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllTextAsync))]
        public async Task WriteAllTextAsync_DefaultEncoding_CorrectResult()
        {
            var content = "test content \n test content";
            var directory = GetDirectory();
            var file = await directory.GetFileAsync("test.txt");
            await file.WriteAllTextAsync(content);
            var readContent = await file.ReadAllTextAsync();

            Assert.Equal(content, readContent);
        }

        [Theory]
        [MemberData(nameof(Encodings))]
        [Trait("Category", nameof(FileSystemExtensions.WriteAllTextAsync))]
        public async Task WriteAllTextAsync_Encoding_CorrectResult(Encoding encoding)
        {
            var content = "test content \n test content";
            var directory = GetDirectory();
            var file = await directory.GetFileAsync("test.txt");
            await file.WriteAllTextAsync(content, encoding);
            var readContent = await file.ReadAllTextAsync(encoding);

            Assert.Equal(content, readContent);
        }

        #endregion

        #region Rename

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Rename))]
        public void Rename_NotExisted_ThrowsException()
        {
            var directory = GetDirectory();
            var newDirectoryName = GetName(1);
            Assert.ThrowsAny<Exception>(() => directory.Rename(newDirectoryName));
        }
        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Rename))]
        public void Rename_NullName_ThrowsExceptions()
        {
            var directory = GetExistedDirectory();
            Assert.ThrowsAny<Exception>(() => directory.Rename(null));
        }
        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Rename))]
        public void Rename_EmptyName_ThrowsExceptions()
        {
            var directory = GetExistedDirectory();
            Assert.ThrowsAny<Exception>(() => directory.Rename(""));
        }
        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Rename))]
        public void Rename_Valid_CorrectResult()
        {
            var directory = GetExistedDirectory();
            var newDirectoryName = GetName(1);
            var newDirectory = directory.Rename(newDirectoryName);

            Assert.Equal(newDirectoryName, newDirectory.Name);
        }

        #endregion

        #region RenameAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.RenameAsync))]
        public async Task RenameAsync_NotExisted_ThrowsException()
        {
            var directory = GetDirectory();
            var newDirectoryName = GetName(1);
            await Assert.ThrowsAnyAsync<Exception>(() => directory.RenameAsync(newDirectoryName));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.RenameAsync))]
        public async Task RenameAsync_NullName_ThrowsExceptions()
        {
            var directory = GetExistedDirectory();
            await Assert.ThrowsAnyAsync<Exception>(() => directory.RenameAsync(null));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.RenameAsync))]
        public async Task RenameAsync_EmptyName_ThrowsExceptions()
        {
            var directory = GetExistedDirectory();
            await Assert.ThrowsAnyAsync<Exception>(() => directory.RenameAsync(""));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.RenameAsync))]
        public async Task RenameAsync_Valid_CorrectResult()
        {
            // TODO waiting for result
            var directory = GetExistedDirectory();
            var newDirectoryName = GetName(1);
            var newDirectory = await directory.RenameAsync(newDirectoryName);

            Assert.Equal(newDirectoryName, newDirectory.Name);
        }

        #endregion

        #region Move

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public void Move_NotExistedFile_ThrowsException()
        {
            var source = GetDirectory(0).GetFile(GetName(0) + ".txt"); ;
            var destination = GetExistedDirectory().GetFile(GetName(1) + ".txt");
            Assert.ThrowsAny<Exception>(() => source.Move(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public void Move_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            Assert.Throws<IOException>(() => source.Move(source));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public void Move_OntoExistingFile_ThrowException()
        {
            var source = GetExistedFile();
            var destination = GetExistedFile(1);

            Assert.Throws<IOException>(() => source.Move(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public void Move_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory().GetFile("test");

            source.Move(destination);

            Assert.False(source.Exists);
            Assert.True(destination.Exists);
        }

        #endregion

        #region MoveAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public async Task MoveAsync_NotExistedFile_ThrowsException()
        {
            var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt"); ;
            var destination = await GetExistedDirectory().GetFileAsync(GetName(1) + ".txt");
            await Assert.ThrowsAnyAsync<Exception>(async () => await source.MoveAsync(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public async Task MoveAsync_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            await Assert.ThrowsAsync<IOException>(async () => await source.MoveAsync(source));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public async Task MoveAsync_OntoExistingFile_ThrowException()
        {
            var source = GetExistedFile();
            var destination = GetExistedFile(1);

            await Assert.ThrowsAsync<IOException>(async () => await source.MoveAsync(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public async Task MoveAsync_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = await GetExistedDirectory().GetFileAsync("test");

            await source.MoveAsync(destination);

            Assert.False(source.Exists);
            Assert.True(destination.Exists);
        }

        #endregion

        // MoveTo
        // MoveToAsync

        #region Copy

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Copy))]
        public void Copy_NotExistedFile_ThrowsException()
        {
            var source = GetDirectory(0).GetFile(GetName(0) + ".txt"); ;
            var destination = GetExistedDirectory().GetFile(GetName(1) + ".txt");
            Assert.ThrowsAny<Exception>(() => source.Copy(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void Copy_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            Assert.Throws<IOException>(() => source.Copy(source));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void Copy_OntoExistingFile_ThrowException()
        {
            var source = GetExistedFile();
            var destination = GetExistedFile(1);

            Assert.Throws<IOException>(() => source.Copy(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Copy))]
        public void Copy_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory().GetFile("test");

            source.Copy(destination);

            Assert.True(source.Exists);
            Assert.True(destination.Exists);
        }

        #endregion

        #region CopyAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
        public async Task CopyAsync_NotExistedFile_ThrowsException()
        {
            var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt"); ;
            var destination = await GetExistedDirectory().GetFileAsync(GetName(1) + ".txt");
            await Assert.ThrowsAnyAsync<Exception>(() => source.CopyAsync(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
        public async Task CopyAsync_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            await Assert.ThrowsAnyAsync<IOException>(() => source.CopyAsync(source));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
        public async Task CopyAsync_OntoExistingFile_ThrowException()
        {
            var source = GetExistedFile();
            var destination = GetExistedFile(1);

            await Assert.ThrowsAnyAsync<IOException>(() => source.CopyAsync(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
        public async Task CopyAsync_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = await GetExistedDirectory().GetFileAsync("test").ConfigureAwait(false);

            await source.CopyAsync(destination);

            Assert.True(source.Exists);
            Assert.True(destination.Exists);
        }

        #endregion

        #region CopyTo

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void CopyTo_NotExistedFile_ThrowsException()
        {
            var source = GetDirectory(0).GetFile(GetName(0) + ".txt"); ;
            var destination = GetExistedDirectory().GetDirectory("TestDirectory");
            Assert.ThrowsAny<Exception>(() => source.CopyTo(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void CopyTo_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            Assert.Throws<IOException>(() => source.CopyTo(source.Parent));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void CopyTo_OntoExistingFile_Succeeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory();

            var result = source.CopyTo(destination);
            Assert.Equal(source.Name, result.Name);
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
        public void CopyTo_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory().GetDirectory("TestDirectory");

            var result = source.CopyTo(destination);

            Assert.True(source.Exists);
            Assert.True(result.Exists);
        }

        #endregion

        #region CopyToAsync

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
        public async Task CopyToAsync_NotExistedFile_ThrowsException()
        {
            var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt"); ;
            var destination = await GetExistedDirectory().GetDirectoryAsync("TestDirectory");
            await Assert.ThrowsAnyAsync<Exception>(() => source.CopyToAsync(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
        public async Task CopyToAsync_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            await Assert.ThrowsAnyAsync<IOException>(() => source.CopyToAsync(source.Parent));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
        public async Task CopyToAsync_OntoExistingFile_Succeeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory();

            var result = await source.CopyToAsync(destination);
            Assert.Equal(source.Name, result.Name);
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
        public async Task CopyToAsync_File_Succeeds()
        {
            var source = GetExistedFile();
            var destination = await GetExistedDirectory().GetDirectoryAsync("TestDirectory");

            var result = await source.CopyToAsync(destination);

            Assert.True(source.Exists);
            Assert.True(result.Exists);
        }

        #endregion

        // SyncWith
        // SyncWithAsync
    }
}
