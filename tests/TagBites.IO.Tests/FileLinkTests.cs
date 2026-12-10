using System.Security.Cryptography;
using System.Text;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileLink))]
public abstract class FileLinkTests : UnitTestBase
{
    protected FileLinkTests() { }
    protected FileLinkTests(FileSystem fileSystem) : base(fileSystem) { }

    #region GetFileAsync

    [Fact]
    public async Task GetFileAsync_ExistingFile_HasTheSameFullNameAsGetFileAsync()
    {
        var name = GetExistedFile().FullName;

        Assert.Equal(DefaultFileSystem.GetFile(name).FullName, (await DefaultFileSystem.GetFileAsync(name)).FullName);
    }

    [Fact]
    public async Task GetFileAsync_MissingFile_HasTheSameFullNameAsGetFileAsync()
    {
        var name = GetFile().FullName;

        Assert.Equal(DefaultFileSystem.GetFile(name).FullName, (await DefaultFileSystem.GetFileAsync(name)).FullName);
    }

    #endregion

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
        const string name = "Test";
        var file = GetDirectory().GetFile($"{name}.txt");

        Assert.Equal(name, file.NameWithoutExtension);
    }

    #endregion

    #region Extension

    [Fact]
    public void Extension_Null()
    {
        var file = GetDirectory().GetFile("Test");

        Assert.Null(file.Extension);
    }

    [Fact]
    public void Extension_Valid_CorrectResult()
    {
        const string extension = ".txt";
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
        var file = GetExistedFile(); // content is "test", written by UnitTestBase.GetExistedFile()

        if (file.Hash.IsEmpty)
            return;

        using var md5 = MD5.Create();
        var expectedValue = string.Concat(md5.ComputeHash("test"u8.ToArray()).Select(b => b.ToString("x2")));

        Assert.Equal(FileHashAlgorithm.Md5, file.Hash.Algorithm);
        Assert.Equal(expectedValue, file.Hash.Value);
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
        // Local, Zip and Memory alias ContentPath to FullName - no provider here stores content elsewhere.
        var file = GetExistedFile();

        Assert.Equal(file.FullName, file.ContentPath);
    }

    #endregion


    #region OpenRead

    [Fact]
    public void OpenRead_NotExisted_ThrowsFileNotFoundException()
    {
        var file = GetFile();
        Assert.Throws<FileNotFoundException>(() => file.OpenRead().Dispose());
    }

    [Fact]
    public void OpenRead_Existed_ReturnsReadOnlyStream()
    {
        var file = GetExistedFile();
        using var stream = file.OpenRead();

        Assert.True(stream.CanRead);
        Assert.False(stream.CanWrite);
    }

    #endregion

    #region OpenReadAsync

    [Fact]
    public async Task OpenReadAsync_NotExisted_ThrowsFileNotFoundExceptionAsync()
    {
        var file = GetFile();
        await Assert.ThrowsAsync<FileNotFoundException>(async () => await (await file.OpenReadAsync()).DisposeAsync());
    }

    [Fact]
    public async Task OpenReadAsync_Existed_ReturnsReadOnlyStreamAsync()
    {
        var file = GetExistedFile();
        await using var stream = await file.OpenReadAsync();

        Assert.True(stream.CanRead);
        Assert.False(stream.CanWrite);
    }

    #endregion

    #region Write

    [Fact]
    public void Write_NullStream_ThrowException()
    {
        var file = GetFile();
        Assert.Throws<ArgumentNullException>(() => file.Write(null!));
    }

    [Fact]
    public void Write_ReadonlyFile_ThrowException()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var file = GetExistedFile();
        file.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        using var ms = new MemoryStream("test"u8.ToArray());

        if (file.IsReadOnly)
            Assert.Throws<IOException>(() => file.Write(ms));
    }

    [Fact]
    public void Write_NotExistsLocalDisc_ThrowException()
    {
        if (DefaultFileSystem != FileSystem.Local || !OperatingSystem.IsWindows())
            return;

        var file = FileSystem.Local.GetFile("Y://test.txt");
        using var ms = new MemoryStream([]);

        Assert.Throws<DirectoryNotFoundException>(() => file.Write(ms));
    }

    [Fact]
    public void Write_EmptyContent_CorrectResult()
    {
        var file = GetFile();
        using var ms = new MemoryStream([]);
        file.Write(ms);
        var result = file.ReadAllText();

        Assert.Equal(string.Empty, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Write_CorrectResult(bool exists)
    {
        var file = exists ? GetExistedFile() : GetFile();
        const string text = "test";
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
        const string text = "test";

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
        await Assert.ThrowsAsync<ArgumentNullException>(() => file.WriteAsync(null!));
    }

    [Fact]
    public async Task WriteAsync_ReadonlyFile_ThrowException()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var file = GetExistedFile();
        await file.UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });
        await using var ms = new MemoryStream("test"u8.ToArray());

        if (file.IsReadOnly)
            await Assert.ThrowsAsync<IOException>(() => file.WriteAsync(ms));
    }

    [Fact]
    public async Task WriteAsync_EmptyContent_CorrectResult()
    {
        var file = GetFile();
        await using var ms = new MemoryStream([]);
        await file.WriteAsync(ms);
        var result = await file.ReadAllTextAsync();

        Assert.Equal(string.Empty, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WriteAsync_CorrectResult(bool exists)
    {
        var file = exists ? GetExistedFile() : GetFile();
        const string text = "test";
        await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(text));
        await file.WriteAsync(ms);

        var result = await file.ReadAllTextAsync(Encoding.UTF8);

        Assert.True(file.Exists);
        Assert.Equal(text, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenWriteAsync_CorrectResult(bool exists)
    {
        var file = exists ? GetExistedFile() : GetFile();
        const string text = "test";

        await using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(text)))
        await using (var ws = await file.OpenWriteAsync())
            await ms.CopyToAsync(ws);

        var result = await file.ReadAllTextAsync(Encoding.UTF8);

        Assert.True(file.Exists);
        Assert.Equal(text, result);
    }

    #endregion

    #region Read

    [Fact]
    public void Read_ToStream_CorrectResult()
    {
        var file = GetFile();
        file.WriteAllText("test");

        using var ms = new MemoryStream();
        file.Read(ms);

        Assert.Equal("test", Encoding.UTF8.GetString(ms.ToArray()));
    }

    [Fact]
    public async Task ReadAsync_ToStream_CorrectResult()
    {
        var file = GetFile();
        await file.WriteAllTextAsync("test");

        await using var ms = new MemoryStream();
        await file.ReadAsync(ms);

        Assert.Equal("test", Encoding.UTF8.GetString(ms.ToArray()));
    }

    [Fact]
    public void OpenReadWrite_CorrectResult()
    {
        var file = GetFile();
        file.WriteAllText("test");

        using (var stream = file.OpenReadWrite())
        {
            Assert.True(stream.CanRead);
            Assert.True(stream.CanWrite);
        }

        Assert.Equal("test", file.ReadAllText(Encoding.UTF8));
    }

    [Fact]
    public async Task OpenReadWriteAsync_CorrectResult()
    {
        var file = GetFile();
        await file.WriteAllTextAsync("test");

        await using (var stream = await file.OpenReadWriteAsync())
        {
            Assert.True(stream.CanRead);
            Assert.True(stream.CanWrite);
        }

        Assert.Equal("test", await file.ReadAllTextAsync(Encoding.UTF8));
    }

    [Fact]
    public async Task OpenAsync_Read_CorrectResult()
    {
        var file = GetFile();
        await file.WriteAllTextAsync("test");

        await using var stream = await file.OpenAsync(FileAccess.Read);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        Assert.Equal("test", await reader.ReadToEndAsync());
    }

    #endregion

    #region HasEqualContent

    [Fact]
    public void HasEqualContent_NotExisted()
    {
        var file = GetFile();
        Assert.True(file.HasEqualContent(file));
    }

    [Fact]
    public void HasEqualContent_OtherNull_ThrowsException()
    {
        var file = GetFile();
        Assert.Throws<NullReferenceException>(() => file.HasEqualContent(null!));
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
        Assert.True(await file.HasEqualContentAsync(file));
    }

    [Fact]
    public async Task HasEqualContentAsync_OtherNull_ThrowsException()
    {
        var file = GetFile();
        await Assert.ThrowsAsync<NullReferenceException>(() => file.HasEqualContentAsync(null!));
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

    #region Move

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_ToAnotherDirectory_KeepsContent()
    {
        var source = GetExistedFile();
        var destination = GetExistedDirectory(1).GetFile(source.Name);

        source.Move(destination);

        Assert.False(source.Exists);
        Assert.True(destination.Exists);
        Assert.Equal("test", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_ToAnotherDirectory_KeepsContentAsync()
    {
        var source = GetExistedFile();
        var destination = GetExistedDirectory(1).GetFile(source.Name);

        await source.MoveAsync(destination);

        Assert.False(source.Exists);
        Assert.True(destination.Exists);
        Assert.Equal("test", await destination.ReadAllTextAsync());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_OntoExistingWithoutOverwrite_LeavesBothFiles()
    {
        var source = GetExistedFile();
        var destination = GetExistedDirectory(1).GetFile(source.Name);
        destination.WriteAllText("other");

        Assert.ThrowsAny<Exception>(() => source.Move(destination));

        Assert.True(source.Exists);
        Assert.Equal("test", source.ReadAllText());
        Assert.Equal("other", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_OntoExistingWithOverwrite_ReplacesContent()
    {
        var source = GetExistedFile();
        var destination = GetExistedDirectory(1).GetFile(source.Name);
        destination.WriteAllText("other");

        source.Move(destination, true);

        Assert.False(source.Exists);
        Assert.Equal("test", destination.ReadAllText());
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    [Trait("Category", nameof(FileSystemExtensions))]
    public async Task Transfer_FileOntoItself_KeepsTheContentAsync(string operation, bool async, bool mounted)
    {
        var directory = mounted ? Mount(GetExistedDirectory()) : GetExistedDirectory();
        var file = directory.GetFile("Notes.txt");
        file.WriteAllText("content");

        await TransferAsync(operation, async, file, directory.GetFile("Notes.txt"));

        Assert.Equal("content", directory.GetFile("Notes.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    [Trait("Category", nameof(FileSystemExtensions))]
    public async Task Transfer_FileNameCaseChange_KeepsTheContentAsync(string operation, bool async, bool mounted)
    {
        var directory = mounted ? Mount(GetExistedDirectory()) : GetExistedDirectory();
        var file = directory.GetFile("Notes.txt");
        file.WriteAllText("content");

        await TransferAsync(operation, async, file, directory.GetFile("notes.txt"));

        Assert.Equal("content", directory.GetFile("notes.txt").ReadAllText());
        if (operation == nameof(FileSystemExtensions.Move))
            Assert.Equal("notes.txt", Assert.Single(directory.GetLinks()).Name);
    }

    #endregion

    #region SpecialCharacters

    [Theory]
    [InlineData("file with spaces.txt")]
    [InlineData("file-with-dashes_and_underscores.txt")]
    [InlineData("file (with parens) [and brackets].txt")]
    [InlineData("file's apostrophe & ampersand + plus % percent.txt")]
    [InlineData("unicode-日本語-file.txt")]
    [InlineData("emoji-😀-file.txt")]
    [InlineData("two.dots.in.name.txt")]
    public void WriteAllText_ThenReadAllText_SpecialCharactersInName_RoundTrips(string fileName)
    {
        // FluentFTP rejects '%' in paths as URL-encoded injection, unless SanitizerMode is relaxed.
        if (DefaultFileSystem.Kind == "ftp" && fileName.Contains('%'))
            return;

        var file = GetDirectory().GetFile(fileName);

        file.WriteAllText("content");

        Assert.True(file.Exists);
        Assert.Equal(fileName, file.Name);
        Assert.Equal("content", file.ReadAllText());
    }

    #endregion

    #region Open

    [Fact]
    [Trait("Category", nameof(FileLink.Open))]
    public void Open_Read_ReadsContent()
    {
        var file = GetExistedFile();
        file.WriteAllText("content");

        using var stream = file.Open(FileAccess.Read);

        Assert.True(stream.CanRead);
        Assert.Equal("content", ReadAllText(stream));
    }

    [Fact]
    [Trait("Category", nameof(FileLink.Open))]
    public void Open_WriteNewFile_WritesContent()
    {
        var file = GetFile();

        using (var stream = file.Open(FileAccess.Write))
            WriteAllText(stream, "written");

        Assert.Equal("written", file.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileLink.OpenWrite))]
    public void OpenWrite_ReadonlyFile_Fails()
    {
        var file = GetExistedFile();
        var metadata = new FileSystemLinkMetadata { IsReadOnly = true };

        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
        {
            Assert.ThrowsAny<NotSupportedException>(() => file.UpdateMetadata(metadata));
            return;
        }

        file.UpdateMetadata(metadata);
        Assert.True(file.IsReadOnly);

        Assert.ThrowsAny<IOException>(() =>
        {
            using var stream = file.OpenWrite();
        });
    }

    [Fact]
    [Trait("Category", nameof(FileLink.OpenReadWrite))]
    public void OpenReadWrite_ReadonlyFile_Fails()
    {
        var file = GetExistedFile();
        var metadata = new FileSystemLinkMetadata { IsReadOnly = true };

        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
        {
            Assert.ThrowsAny<NotSupportedException>(() => file.UpdateMetadata(metadata));
            return;
        }

        file.UpdateMetadata(metadata);

        Assert.ThrowsAny<IOException>(() =>
        {
            using var stream = file.OpenReadWrite();
        });
    }

    [Fact]
    [Trait("Category", nameof(FileLink.Open))]
    public void Open_WriteExistingFile_Fails()
    {
        var file = GetExistedFile();

        // Direct-access providers fail on Open, the rest defer the write and fail on close.
        Assert.ThrowsAny<IOException>(() =>
        {
            using var stream = file.Open(FileAccess.Write);
        });

        Assert.Equal("test", file.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileLink.Open))]
    public void Open_ReadWriteNewFile_AllowsBothDirections()
    {
        var file = GetFile();

        using var stream = file.Open(FileAccess.ReadWrite);

        Assert.True(stream.CanRead);
        Assert.True(stream.CanWrite);
    }

    [Fact]
    [Trait("Category", nameof(FileLink.OpenAsync))]
    public async Task OpenAsync_Read_ReadsContentAsync()
    {
        var file = GetExistedFile();
        file.WriteAllText("content");

        await using var stream = await file.OpenAsync(FileAccess.Read);

        Assert.Equal("content", ReadAllText(stream));
    }

    private static string ReadAllText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);
        return reader.ReadToEnd();
    }
    private static void WriteAllText(Stream stream, string content)
    {
        var buffer = Encoding.UTF8.GetBytes(content);
        stream.Write(buffer, 0, buffer.Length);
    }

    #endregion
}
