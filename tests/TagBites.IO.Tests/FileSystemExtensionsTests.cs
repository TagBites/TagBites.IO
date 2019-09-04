using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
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
            var file = directory.GetFile("test.txt");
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
            var file = directory.GetFile("test.txt");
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
        public void Move_FileOntoSameDirectory_ThrowException()
        {
            var source = GetExistedFile();

            Assert.Throws<IOException>(() => source.Move(source));
        }

        [Fact]
        public void Move_OntoExistingFile_ThrowException()
        {
            var source = GetExistedFile();
            var destination = GetExistedFile(1);

            Assert.Throws<IOException>(() => source.Move(destination));
        }

        [Fact]
        [Trait("Category", nameof(FileSystemExtensions.Move))]
        public void Move_File_Succeds()
        {
            var source = GetExistedFile();
            var destination = GetExistedDirectory().GetFile("test");

            source.Move(destination);

            Assert.False(source.Exists);
            Assert.True(destination.Exists);
        }

        #endregion

        // MoveAsync
        // MoveTo
        // MoveToAsync
        // Copy
        // CopyAsync
        // CopyTo
        // CopyToAsync
        // SyncWith
        // SyncWithAsync
    }
}
