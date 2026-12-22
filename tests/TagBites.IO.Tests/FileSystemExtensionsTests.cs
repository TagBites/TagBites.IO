using System.Text;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemExtensions))]
public class FileSystemExtensionsTests : UnitTestBase
{
    public static object[][] Encodings { get; } =
    [
        [Encoding.ASCII],
        [Encoding.BigEndianUnicode],
        [Encoding.Default],
        [Encoding.Unicode],
        [Encoding.UTF32],
        [Encoding.UTF8]
    ];

    #region ReadAllBytes

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytes))]
    public void ReadAllBytes_DefaultEncoding_CorrectResult()
    {
        var content = "test content \n test content"u8.ToArray();
        var directory = GetDirectory();
        var file = directory.GetFile("test.txt");
        using var stream = new MemoryStream(content);
        file.Write(stream);
        var readContent = file.ReadAllBytes();

        Assert.Equal(content, readContent);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytes))]
    public void ReadAllBytes_MissingFile_ThrowsFileNotFoundException()
    {
        Assert.Throws<FileNotFoundException>(() => GetDirectory().GetFile("missing.txt").ReadAllBytes());
    }

    #endregion

    #region ReadAllBytesAsync

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytesAsync))]
    public async Task ReadAllBytesAsync_DefaultEncoding_CorrectResult()
    {
        var content = "test content \n test content"u8.ToArray();
        var directory = GetDirectory();
        var file = await directory.GetFileAsync("test.txt");
        using var stream = new MemoryStream(content);
        await file.WriteAsync(stream);
        var readContent = await file.ReadAllBytesAsync();

        Assert.Equal(content, readContent);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytesAsync))]
    public async Task ReadAllBytesAsync_MissingFile_ThrowsFileNotFoundExceptionAsync()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() => GetDirectory().GetFile("missing.txt").ReadAllBytesAsync());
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
        Assert.ThrowsAny<Exception>(() => directory.Rename(null!));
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

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public void Rename_SameName_ReturnsSourceLink()
    {
        var source = GetExistedFile();

        var result = source.Rename(source.Name);

        Assert.Same(source, result);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public void Rename_WithoutParent_MovesContent()
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations());
        fileSystem.GetFile("notes.txt").WriteAllText("notes");
        fileSystem.GetFile("reports/january.txt").WriteAllText("january");
        Assert.Null(fileSystem.GetFile("notes.txt").Parent);

        Assert.Equal("summary.txt", fileSystem.GetFile("notes.txt").Rename("summary.txt").FullName);
        Assert.Equal("archive", fileSystem.GetDirectory("reports").Rename("archive").FullName);

        Assert.Equal("notes", fileSystem.GetFile("summary.txt").ReadAllText());
        Assert.Equal("january", fileSystem.GetFile("archive/january.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public void Rename_Directory_MovesContent()
    {
        var source = GetExistedDirectory();
        source.GetFile("inner.txt").WriteAllText("content");

        var result = (DirectoryLink)source.Rename("renamed");

        Assert.False(source.Exists);
        Assert.Equal("content", result.GetFile("inner.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public void Rename_RootLevelFile_ResolvesNewNameAgainstFileSystemRoot()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("draft.txt");
        source.WriteAllText("content");
        Assert.Equal(fileSystem.Root, source.Parent);

        var result = source.Rename("final.txt");

        Assert.Equal("/final.txt", result.FullName);
        Assert.Equal("content", ((FileLink)result).ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public void Rename_RootLevelDirectory_ResolvesNewNameAgainstFileSystemRoot()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("drafts");
        source.Create();
        Assert.Equal(fileSystem.Root, source.Parent);

        var result = source.Rename("final");

        Assert.Equal("/final", result.FullName);
        Assert.True(result.Exists);
    }

    [Theory]
    [InlineData("archive\\notes.txt", false)]
    [InlineData("archive\\notes.txt", true)]
    [InlineData("archive/notes.txt", false)]
    [InlineData("archive/notes.txt", true)]
    [InlineData("..", false)]
    [InlineData("..", true)]
    [InlineData(".", false)]
    [InlineData(".", true)]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public async Task Rename_NameIsNotASingleSegment_ThrowsArgumentExceptionAsync(string newName, bool async)
    {
        var directory = MemoryFileSystem.CreateMemory().GetDirectory("/reports");
        directory.GetFile("2026/notes.txt").WriteAllText("notes");

        foreach (var source in new FileSystemStructureLink[] { directory.GetFile("2026/notes.txt"), directory.GetDirectory("2026") })
            await Assert.ThrowsAsync<ArgumentException>(() => async ? source.RenameAsync(newName) : Task.Run(() => source.Rename(newName)));

        Assert.Equal("notes", directory.GetFile("2026/notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData("report:2026.txt", false)]
    [InlineData("report:2026.txt", true)]
    [InlineData("a*b?c<d>|\".txt", false)]
    [InlineData("a*b?c<d>|\".txt", true)]
    [Trait("Category", nameof(FileSystemExtensions.Rename))]
    public async Task Rename_NameTheHostRejects_MovesTheContentAsync(string newName, bool async)
    {
        var source = MemoryFileSystem.CreateMemory().GetFile("/reports/notes.txt");
        source.WriteAllText("notes");

        var result = async ? await source.RenameAsync(newName) : source.Rename(newName);

        Assert.Equal("/reports/" + newName, result.FullName);
        Assert.Equal("notes", ((FileLink)result).ReadAllText());
        Assert.False(source.Exists);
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
        await Assert.ThrowsAnyAsync<Exception>(() => directory.RenameAsync(null!));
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
        var directory = GetExistedDirectory();
        var newDirectoryName = GetName(1);
        var newDirectory = await directory.RenameAsync(newDirectoryName);

        Assert.Equal(newDirectoryName, newDirectory.Name);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.RenameAsync))]
    public async Task RenameAsync_SameName_ReturnsSourceLinkAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("content");

        var result = await source.RenameAsync(source.Name);

        Assert.Same(source, result);
        Assert.Equal("content", source.ReadAllText());
    }

    #endregion

    #region Move

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_NotExistedFile_ThrowsException()
    {
        var source = GetDirectory(0).GetFile(GetName(0) + ".txt");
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
        var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt");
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

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        source.GetFile("inner.txt").WriteAllText("test");
        var destination = GetDirectory(1);

        source.Move(destination);

        Assert.False(source.Exists);
        Assert.True(destination.Exists);
        Assert.True(destination.GetFile("inner.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public async Task MoveAsync_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        await (await source.GetFileAsync("inner.txt")).WriteAllTextAsync("test");
        var destination = GetDirectory(1);

        await source.MoveAsync(destination);

        Assert.False(source.Exists);
        Assert.True(destination.Exists);
        Assert.True((await destination.GetFileAsync("inner.txt")).Exists);
    }

    #endregion

    #region MoveTo

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveTo))]
    public void MoveTo_File_Succeeds()
    {
        var source = GetExistedFile();
        var destinationDirectory = GetExistedDirectory(1);

        var result = source.MoveTo(destinationDirectory);

        Assert.False(source.Exists);
        Assert.True(result.Exists);
        Assert.Equal(source.Name, result.Name);
        Assert.Equal(destinationDirectory.FullName, result.ParentFullName);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveTo))]
    public void MoveTo_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        source.GetFile("inner.txt").WriteAllText("test");
        var destinationDirectory = GetExistedDirectory(1);

        var result = (DirectoryLink)source.MoveTo(destinationDirectory);

        Assert.False(source.Exists);
        Assert.True(result.Exists);
        Assert.True(result.GetFile("inner.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveTo))]
    public void MoveTo_OntoExistingFile_ThrowsException()
    {
        var source = GetExistedFile();
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("existing");

        Assert.Throws<IOException>(() => source.MoveTo(destinationDirectory));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveTo))]
    public void MoveTo_Overwrite_ReplacesExistingFile()
    {
        var source = GetExistedFile();
        source.WriteAllText("new content");
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("old content");

        var result = (FileLink)source.MoveTo(destinationDirectory, overwrite: true);

        Assert.Equal("new content", result.ReadAllText());
    }

    #endregion

    #region MoveToAsync

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveToAsync))]
    public async Task MoveToAsync_File_Succeeds()
    {
        var source = GetExistedFile();
        var destinationDirectory = GetExistedDirectory(1);

        var result = await source.MoveToAsync(destinationDirectory);

        Assert.False(source.Exists);
        Assert.True(result.Exists);
        Assert.Equal(source.Name, result.Name);
        Assert.Equal(destinationDirectory.FullName, result.ParentFullName);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveToAsync))]
    public async Task MoveToAsync_OntoExistingFile_ThrowsException()
    {
        var source = GetExistedFile();
        var destinationDirectory = GetExistedDirectory(1);
        await (await destinationDirectory.GetFileAsync(source.Name)).WriteAllTextAsync("existing");

        await Assert.ThrowsAsync<IOException>(() => source.MoveToAsync(destinationDirectory));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveToAsync))]
    public async Task MoveToAsync_Overwrite_ReplacesExistingFile()
    {
        var source = GetExistedFile();
        await source.WriteAllTextAsync("new content");
        var destinationDirectory = GetExistedDirectory(1);
        await (await destinationDirectory.GetFileAsync(source.Name)).WriteAllTextAsync("old content");

        var result = (FileLink)await source.MoveToAsync(destinationDirectory, overwrite: true);

        Assert.Equal("new content", await result.ReadAllTextAsync());
    }

    #endregion

    #region Copy

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Copy))]
    public void Copy_NotExistedFile_ThrowsException()
    {
        var source = GetDirectory(0).GetFile(GetName(0) + ".txt");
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

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Copy))]
    public void Copy_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        source.GetFile("inner.txt").WriteAllText("test");
        var destination = GetDirectory(1);

        source.Copy(destination);

        Assert.True(source.Exists);
        Assert.True(source.GetFile("inner.txt").Exists);
        Assert.True(destination.Exists);
        Assert.True(destination.GetFile("inner.txt").Exists);
    }

    #endregion

    #region CopyAsync

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
    public async Task CopyAsync_NotExistedFile_ThrowsException()
    {
        var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt");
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
        var destination = await GetExistedDirectory().GetFileAsync("test");

        await source.CopyAsync(destination);

        Assert.True(source.Exists);
        Assert.True(destination.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyAsync))]
    public async Task CopyAsync_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        await (await source.GetFileAsync("inner.txt")).WriteAllTextAsync("test");
        var destination = GetDirectory(1);

        await source.CopyAsync(destination);

        Assert.True(source.Exists);
        Assert.True((await source.GetFileAsync("inner.txt")).Exists);
        Assert.True(destination.Exists);
        Assert.True((await destination.GetFileAsync("inner.txt")).Exists);
    }

    #endregion

    #region CopyTo

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
    public void CopyTo_NotExistedFile_ThrowsException()
    {
        var source = GetDirectory(0).GetFile(GetName(0) + ".txt");
        var destination = GetExistedDirectory().GetDirectory("TestDirectory");
        Assert.ThrowsAny<Exception>(() => source.CopyTo(destination));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
    public void CopyTo_FileOntoSameDirectory_ThrowException()
    {
        var source = GetExistedFile();

        Assert.Throws<IOException>(() => source.CopyTo(source.Parent!));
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

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyTo))]
    public void CopyTo_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        source.GetFile("inner.txt").WriteAllText("test");
        var destinationParent = GetExistedDirectory(1);

        var result = (DirectoryLink)source.CopyTo(destinationParent);

        Assert.True(source.Exists);
        Assert.True(result.Exists);
        Assert.True(result.GetFile("inner.txt").Exists);
    }

    #endregion

    #region CopyToAsync

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
    public async Task CopyToAsync_NotExistedFile_ThrowsException()
    {
        var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt");
        var destination = await GetExistedDirectory().GetDirectoryAsync("TestDirectory");
        await Assert.ThrowsAnyAsync<Exception>(() => source.CopyToAsync(destination));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
    public async Task CopyToAsync_FileOntoSameDirectory_ThrowException()
    {
        var source = GetExistedFile();

        await Assert.ThrowsAnyAsync<IOException>(() => source.CopyToAsync(source.Parent!));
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

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.CopyToAsync))]
    public async Task CopyToAsync_Directory_Succeeds()
    {
        var source = GetExistedDirectory();
        await (await source.GetFileAsync("inner.txt")).WriteAllTextAsync("test");
        var destinationParent = GetExistedDirectory(1);

        var result = (DirectoryLink)await source.CopyToAsync(destinationParent);

        Assert.True(source.Exists);
        Assert.True(result.Exists);
        Assert.True((await result.GetFileAsync("inner.txt")).Exists);
    }

    #endregion

    #region SyncWith

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_OneWay_CopiesNewAndChangedFilesButKeepsExtraDestinationFiles()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetExistedDirectory(1);
        destination.GetFile("stale.txt").WriteAllText("stale");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
        Assert.True(destination.GetFile("stale.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_OneWayWithRemoveNotExisting_RemovesExtraDestinationFiles()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetExistedDirectory(1);
        destination.GetFile("stale.txt").WriteAllText("stale");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.Equal("a", destination.GetFile("a.txt").ReadAllText());
        Assert.False(destination.GetFile("stale.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_IgnoredPaths_SkipsMatchingEntries()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        source.GetFile("ignored.txt").WriteAllText("ignored");
        var destination = GetExistedDirectory(1);

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay, [source.GetFile("ignored.txt").FullName]);

        Assert.True(destination.GetFile("a.txt").Exists);
        Assert.False(destination.GetFile("ignored.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_File_CopiesContent()
    {
        var source = GetExistedFile();
        source.WriteAllText("content");
        var destination = GetExistedDirectory(1).GetFile("dest.txt");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_SameLengthDifferentContent_OverwritesDestination()
    {
        var source = GetExistedFile();
        source.WriteAllText("aaaa");
        var destination = GetExistedDirectory(1).GetFile("dest.txt");
        destination.WriteAllText("bbbb");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("aaaa", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public async Task SyncWithAsync_SameLengthDifferentContent_OverwritesDestinationAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("aaaa");
        var destination = GetExistedDirectory(1).GetFile("dest.txt");
        destination.WriteAllText("bbbb");

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("aaaa", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_IdenticalContent_LeavesDestinationUntouched()
    {
        var source = GetExistedFile();
        source.WriteAllText("content");
        var destination = GetExistedDirectory(1).GetFile("dest.txt");
        destination.WriteAllText("content");
        var modifyTime = destination.ModifyTime;

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);

        destination.RefreshInfo();

        Assert.Equal("content", destination.ReadAllText());
        Assert.Equal(modifyTime, destination.ModifyTime);
    }

    #endregion

    #region SyncWithAsync

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_OneWay_CopiesNewAndChangedFilesButKeepsExtraDestinationFiles()
    {
        var source = GetExistedDirectory();
        await (await source.GetFileAsync("a.txt")).WriteAllTextAsync("a");
        var destination = GetExistedDirectory(1);
        await (await destination.GetFileAsync("stale.txt")).WriteAllTextAsync("stale");

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("a", await (await destination.GetFileAsync("a.txt")).ReadAllTextAsync());
        Assert.True((await destination.GetFileAsync("stale.txt")).Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_OneWayWithRemoveNotExisting_RemovesExtraDestinationFiles()
    {
        var source = GetExistedDirectory();
        await (await source.GetFileAsync("a.txt")).WriteAllTextAsync("a");
        var destination = GetExistedDirectory(1);
        await (await destination.GetFileAsync("stale.txt")).WriteAllTextAsync("stale");

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.Equal("a", await (await destination.GetFileAsync("a.txt")).ReadAllTextAsync());
        Assert.False((await destination.GetFileAsync("stale.txt")).Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_File_CopiesContent()
    {
        var source = GetExistedFile();
        await source.WriteAllTextAsync("content");
        var destination = await GetExistedDirectory(1).GetFileAsync("dest.txt");

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", await destination.ReadAllTextAsync());
    }

    #endregion

    #region ConflictResolveMode

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_ConflictResolveModeSkip_LeavesDestinationUnchanged()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Copy(destination, FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_ConflictResolveModeError_ThrowsIOException()
    {
        var source = GetExistedFile();
        var destination = GetExistedFile(1);

        Assert.Throws<IOException>(() => source.Copy(destination, FileSystemConflictResolveMode.Error));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_ConflictResolveModeChangeSourceName_KeepsDestinationAndCreatesSiblingWithSourceContent()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Copy(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("old", destination.ReadAllText());
        var siblings = destination.Parent!.GetFiles();
        Assert.Contains(siblings, f => f.FullName != destination.FullName && f.ReadAllText() == "new");
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictResolveModeChangeSourceName_KeepsDestinationAndCreatesSibling()
    {
        var source = GetExistedDirectory();
        source.GetFile("report.txt").WriteAllText("new");
        var destination = GetExistedDirectory(1);
        destination.GetFile("report.txt").WriteAllText("old");

        source.Copy(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("old", destination.GetFile("report.txt").ReadAllText());
        var siblings = destination.Parent!.GetDirectories();
        Assert.Contains(siblings, x => x.FullName != destination.FullName && x.GetFile("report.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_RootLevelFileConflictResolveModeChangeSourceName_CreatesSiblingInTheRoot()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("source.txt");
        source.WriteAllText("new");
        var destination = fileSystem.GetFile("report.txt");
        destination.WriteAllText("old");
        Assert.Equal(fileSystem.Root, destination.Parent);

        source.Copy(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("old", destination.ReadAllText());
        Assert.Equal("new", fileSystem.GetFile("report 2.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_RootLevelDirectoryConflictResolveModeChangeSourceName_CreatesSiblingInTheRoot()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("source");
        source.GetFile("report.txt").WriteAllText("new");
        var destination = fileSystem.GetDirectory("archive");
        destination.Create();
        Assert.Equal(fileSystem.Root, destination.Parent);

        source.Copy(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("new", fileSystem.GetFile("archive 2/report.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_ConflictResolveModeOverwrite_ReplacesDestinationContent()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Copy(destination, FileSystemConflictResolveMode.Overwrite);

        Assert.Equal("new", destination.ReadAllText());
        Assert.True(source.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Move_ConflictResolveModeOverwrite_ReplacesDestinationAndRemovesSource()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Move(destination, FileSystemConflictResolveMode.Overwrite);

        Assert.Equal("new", destination.ReadAllText());
        Assert.False(source.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveDelegate))]
    public void Copy_ConflictResolver_IsCalledWithBothLinks()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        IFileSystemLink? resolvedSource = null;
        IFileSystemLink? resolvedDestination = null;

        source.Copy(destination, (s, d) =>
        {
            resolvedSource = s;
            resolvedDestination = d;
            return FileSystemConflictResolveMode.Overwrite;
        });

        Assert.Equal(source.FullName, resolvedSource!.FullName);
        Assert.Equal(destination.FullName, resolvedDestination!.FullName);
        Assert.Equal("new", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveDelegate))]
    public void Copy_ConflictResolverReturnsSkip_LeavesDestinationUntouched()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Copy(destination, (_, _) => FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveDelegate))]
    public void Copy_ConflictResolverReturnsError_ThrowsIOException()
    {
        var source = GetExistedFile();
        var destination = GetExistedFile(1);

        Assert.Throws<IOException>(() => source.Copy(destination, (_, _) => FileSystemConflictResolveMode.Error));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveDelegate))]
    public void Copy_ConflictResolver_IsNotCalledWithoutConflict()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetDirectory().GetFile("missing.txt");

        var called = false;
        source.Copy(destination, (_, _) =>
        {
            called = true;
            return FileSystemConflictResolveMode.Error;
        });

        Assert.False(called);
        Assert.Equal("new", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveDelegate))]
    public async Task MoveAsync_ConflictResolverReturnsOverwrite_ReplacesDestinationAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        await source.MoveAsync(destination, (_, _) => FileSystemConflictResolveMode.Overwrite);

        Assert.Equal("new", destination.ReadAllText());
        Assert.False(source.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_FileConflictMergeDirectories_ThrowsIOException()
    {
        // MergeDirectories only makes sense for directory conflicts - for a file conflict it behaves like Error.
        var source = GetExistedFile();
        var destination = GetExistedFile(1);

        Assert.Throws<IOException>(() => source.Copy(destination, FileSystemConflictResolveMode.MergeDirectories));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictMergeDirectories_MergesChildrenKeepingBothSides()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        source.Copy(destination, FileSystemConflictResolveMode.MergeDirectories);

        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Move_DirectoryConflictMergeDirectories_MergesChildrenIntoExistingDestination()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        source.Move(destination, FileSystemConflictResolveMode.MergeDirectories);

        Assert.False(source.Exists);
        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    #endregion

    #region ExceptionResolver

    [Fact]
    [Trait("Category", nameof(FileSystemExceptionResolveDelegate))]
    public void Copy_ExceptionResolverNotProvided_PropagatesWriteFailureImmediately()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var source = GetExistedFile();
        var destination = GetExistedFile(1);
        destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        Assert.Throws<IOException>(() => source.Copy(destination, overwrite: true));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExceptionResolveDelegate))]
    public void Copy_ExceptionResolverSkip_SwallowsWriteFailureAndDoesNotThrow()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var source = GetExistedFile();
        var destination = GetExistedFile(1);
        destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var attempts = new List<int>();
        source.Copy(destination, overwrite: true, exceptionResolver: (_, _, _, attempt) =>
        {
            attempts.Add(attempt);
            return FileSystemExceptionResolveMode.Skip;
        });

        Assert.Equal(new[] { 1 }, attempts);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExceptionResolveDelegate))]
    public void Copy_ExceptionResolverRetry_RetriesUntilWriteSucceeds()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var source = GetExistedFile();
        source.WriteAllText("new content");
        var destination = GetExistedFile(1);
        destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var lastAttempt = 0;
        source.Copy(destination, overwrite: true, exceptionResolver: (_, _, _, attempt) =>
        {
            lastAttempt = attempt;
            destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = false });
            return FileSystemExceptionResolveMode.Retry;
        });

        Assert.Equal(1, lastAttempt);
        Assert.Equal("new content", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExceptionResolveDelegate))]
    public async Task CopyAsync_ExceptionResolverSkip_SwallowsWriteFailureAndDoesNotThrow()
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var source = GetExistedFile();
        var destination = GetExistedFile(1);
        await destination.UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var attempts = new List<int>();
        await source.CopyAsync(destination, overwrite: true, exceptionResolver: (_, _, _, attempt) =>
        {
            attempts.Add(attempt);
            return FileSystemExceptionResolveMode.Skip;
        });

        Assert.Equal(new[] { 1 }, attempts);
    }

    #endregion

    #region Argument validation

    [Fact]
    public void ReadAllBytes_NullSource_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((IFileResourceLink)null!).ReadAllBytes());
    }

    [Fact]
    public async Task ReadAllBytesAsync_NullSource_ThrowsArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => ((IFileResourceLink)null!).ReadAllBytesAsync());
    }

    [Fact]
    public void ReadAllText_NullSource_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((IFileResourceLink)null!).ReadAllText(Encoding.UTF8));
    }

    [Fact]
    public void ReadAllText_NullEncoding_ThrowsArgumentNullException()
    {
        var file = GetExistedFile();
        Assert.Throws<ArgumentNullException>(() => file.ReadAllText(null!));
    }

    [Fact]
    public async Task ReadAllTextAsync_NullSource_ThrowsArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => ((IFileResourceLink)null!).ReadAllTextAsync(Encoding.UTF8));
    }

    [Fact]
    public async Task ReadAllTextAsync_NullEncoding_ThrowsArgumentNullExceptionAsync()
    {
        var file = GetExistedFile();
        await Assert.ThrowsAsync<ArgumentNullException>(() => file.ReadAllTextAsync(null!));
    }

    [Fact]
    public void WriteAllText_NullSource_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((FileLink)null!).WriteAllText("content", Encoding.UTF8));
    }

    [Fact]
    public void WriteAllText_NullContent_ThrowsArgumentNullException()
    {
        var file = GetFile();
        Assert.Throws<ArgumentNullException>(() => file.WriteAllText(null!, Encoding.UTF8));
    }

    [Fact]
    public void WriteAllText_NullEncoding_ThrowsArgumentNullException()
    {
        var file = GetFile();
        Assert.Throws<ArgumentNullException>(() => file.WriteAllText("content", null!));
    }

    [Fact]
    public async Task WriteAllTextAsync_NullSource_ThrowsArgumentNullExceptionAsync()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => ((FileLink)null!).WriteAllTextAsync("content", Encoding.UTF8));
    }

    [Fact]
    public async Task WriteAllTextAsync_NullContent_ThrowsArgumentNullExceptionAsync()
    {
        var file = GetFile();
        await Assert.ThrowsAsync<ArgumentNullException>(() => file.WriteAllTextAsync(null!, Encoding.UTF8));
    }

    [Fact]
    public async Task WriteAllTextAsync_NullEncoding_ThrowsArgumentNullExceptionAsync()
    {
        var file = GetFile();
        await Assert.ThrowsAsync<ArgumentNullException>(() => file.WriteAllTextAsync("content", null!));
    }

    #endregion

    #region Reading edge cases

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytes))]
    public void ReadAllBytes_EmptyFile_ReturnsEmptyArray()
    {
        var file = GetFile();
        file.WriteAllText(string.Empty);

        Assert.Empty(file.ReadAllBytes());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytesAsync))]
    public async Task ReadAllBytesAsync_EmptyFile_ReturnsEmptyArrayAsync()
    {
        var file = GetFile();
        file.WriteAllText(string.Empty);

        Assert.Empty(await file.ReadAllBytesAsync());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytes))]
    public void ReadAllBytes_NonSeekableStream_ReadsWholeContent()
    {
        var content = CreateContent(10000);
        var link = new NonSeekableResourceLink(content);

        Assert.Equal(content, link.ReadAllBytes());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.ReadAllBytesAsync))]
    public async Task ReadAllBytesAsync_NonSeekableStream_ReadsWholeContentAsync()
    {
        var content = CreateContent(10000);
        var link = new NonSeekableResourceLink(content);

        Assert.Equal(content, await link.ReadAllBytesAsync());
    }

    #endregion

    #region ConflictResolveMode on the remaining overloads

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task MoveAsync_FileConflictResolveModeOverwrite_ReplacesDestinationAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        await source.MoveAsync(destination, FileSystemConflictResolveMode.Overwrite);

        Assert.False(source.Exists);
        Assert.Equal("new", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task MoveAsync_DirectoryConflictResolveModeMergeDirectories_MergesChildrenAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        await source.MoveAsync(destination, FileSystemConflictResolveMode.MergeDirectories);

        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_FileConflictResolveModeSkip_LeavesDestinationUnchangedAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destination.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryConflictResolveModeMergeDirectories_MergesChildrenAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.MergeDirectories);

        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void MoveTo_ConflictResolveModeOverwrite_ReplacesExistingFile()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("old");

        var result = (FileLink)source.MoveTo(destinationDirectory, FileSystemConflictResolveMode.Overwrite);

        Assert.Equal("new", result.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task MoveToAsync_ConflictResolveModeOverwrite_ReplacesExistingFileAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("old");

        var result = (FileLink)await source.MoveToAsync(destinationDirectory, FileSystemConflictResolveMode.Overwrite);

        Assert.Equal("new", result.ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void CopyTo_ConflictResolveModeSkip_LeavesExistingFileUnchanged()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("old");

        source.CopyTo(destinationDirectory, FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destinationDirectory.GetFile(source.Name).ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyToAsync_ConflictResolveModeSkip_LeavesExistingFileUnchangedAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destinationDirectory = GetExistedDirectory(1);
        destinationDirectory.GetFile(source.Name).WriteAllText("old");

        await source.CopyToAsync(destinationDirectory, FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destinationDirectory.GetFile(source.Name).ReadAllText());
    }

    #endregion

    #region Directory conflicts

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictSkip_LeavesDestinationUnchanged()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        source.Copy(destination, FileSystemConflictResolveMode.Skip);

        Assert.False(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictOverwrite_ReplacesDestination()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        source.Copy(destination, FileSystemConflictResolveMode.Overwrite);

        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.False(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictError_ThrowsIOException()
    {
        var source = GetExistedDirectory();
        var destination = GetExistedDirectory(1);

        Assert.Throws<IOException>(() => source.Copy(destination, FileSystemConflictResolveMode.Error));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryConflictUnknownMode_ThrowsArgumentOutOfRangeException()
    {
        var source = GetExistedDirectory();
        var destination = GetExistedDirectory(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => source.Copy(destination, (FileSystemConflictResolveMode)99));
    }

    [Theory]
    [InlineData(FileSystemConflictResolveMode.Overwrite)]
    [InlineData(FileSystemConflictResolveMode.MergeDirectories)]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_DirectoryOntoFilePath_ThrowsIOException(FileSystemConflictResolveMode mode)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        Assert.Throws<IOException>(() => source.Copy(fileSystem.GetDirectory("/archive"), mode));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_DestinationPathHoldsFile_ReplacesItWithTheDirectory()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        source.SyncWith(fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", fileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_OneWayWithRemoveNotExisting_RemovesStaleDestinationDirectories()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetExistedDirectory(1);
        destination.GetFile("stale/report.txt").WriteAllText("stale");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.True(destination.GetFile("a.txt").Exists);
        Assert.False(destination.GetDirectory("stale").Exists);
    }

    #endregion

    #region File conflicts

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_FileOntoDirectoryPathConflictOverwrite_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        fileSystem.GetDirectory("/archive").Create();

        Assert.Throws<IOException>(() => source.Copy(fileSystem.GetFile("/archive"), FileSystemConflictResolveMode.Overwrite));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_FileOperationFails_MarksBothLinksForRefresh()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveFile;

        Assert.Throws<IOException>(() => source.Move(fileSystem.GetFile("/archive.txt")));
        Assert.True(source.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_FileToAnotherFileSystem_MovesContent()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetFile("/report.txt");
        source.WriteAllText("content");

        source.Move(destinationFileSystem.GetFile("/archive.txt"));

        Assert.False(source.Exists);
        Assert.Equal("content", destinationFileSystem.GetFile("/archive.txt").ReadAllText());
    }

    #endregion

    #region Cross file system move

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_DirectoryToAnotherFileSystem_RaisesEventsOnBothSides()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");

        var sourceEvents = 0;
        var destinationEvents = 0;
        sourceFileSystem.Moving += (_, _) => sourceEvents++;
        destinationFileSystem.Moved += (_, _) => destinationEvents++;

        source.Move(destinationFileSystem.GetDirectory("/archive"));

        Assert.False(source.Exists);
        Assert.Equal("content", destinationFileSystem.GetFile("/archive/summary.txt").ReadAllText());
        Assert.True(sourceEvents > 0);
        Assert.True(destinationEvents > 0);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_EmptyDirectoryToAnotherFileSystem_CreatesTheDestination()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetDirectory("/reports");
        source.Create();

        source.Move(destinationFileSystem.GetDirectory("/archive"));

        Assert.False(source.Exists);
        Assert.True(destinationFileSystem.GetDirectory("/archive").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_DirectoryOperationFails_MarksBothLinksForRefresh()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveDirectory;

        Assert.Throws<IOException>(() => source.Move(fileSystem.GetDirectory("/archive")));
        Assert.True(source.Exists);
    }

    #endregion

    #region Directory conflicts, asynchronously

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryConflictSkip_LeavesDestinationUnchangedAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.Skip);

        Assert.False(destination.GetFile("fromSource.txt").Exists);
        Assert.True(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryConflictOverwrite_ReplacesDestinationAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("fromSource.txt").WriteAllText("source");
        var destination = GetExistedDirectory(1);
        destination.GetFile("fromDestination.txt").WriteAllText("destination");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.Overwrite);

        Assert.True(destination.GetFile("fromSource.txt").Exists);
        Assert.False(destination.GetFile("fromDestination.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryConflictError_ThrowsIOExceptionAsync()
    {
        var source = GetExistedDirectory();
        var destination = GetExistedDirectory(1);

        await Assert.ThrowsAsync<IOException>(() => source.CopyAsync(destination, FileSystemConflictResolveMode.Error));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryConflictChangeSourceName_CreatesSiblingAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("report.txt").WriteAllText("new");
        var destination = GetExistedDirectory(1);
        destination.GetFile("report.txt").WriteAllText("old");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("old", destination.GetFile("report.txt").ReadAllText());
        var siblings = destination.Parent!.GetDirectories();
        Assert.Contains(siblings, x => x.FullName != destination.FullName && x.GetFile("report.txt").Exists);
    }

    [Theory]
    [InlineData(FileSystemConflictResolveMode.Overwrite)]
    [InlineData(FileSystemConflictResolveMode.MergeDirectories)]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_DirectoryOntoFilePath_ThrowsIOExceptionAsync(FileSystemConflictResolveMode mode)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        await Assert.ThrowsAsync<IOException>(() => source.CopyAsync(fileSystem.GetDirectory("/archive"), mode));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_DestinationPathHoldsFile_ReplacesItWithTheDirectoryAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        await source.SyncWithAsync(fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", fileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_OneWayWithRemoveNotExisting_RemovesStaleDestinationDirectoriesAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        var destination = GetExistedDirectory(1);
        destination.GetFile("stale/report.txt").WriteAllText("stale");

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.True(destination.GetFile("a.txt").Exists);
        Assert.False(destination.GetDirectory("stale").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_DirectoryToAnotherFileSystem_MovesContentAsync()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");

        await source.MoveAsync(destinationFileSystem.GetDirectory("/archive"));

        Assert.False(source.Exists);
        Assert.Equal("content", destinationFileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_EmptyDirectoryToAnotherFileSystem_CreatesTheDestinationAsync()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetDirectory("/reports");
        source.Create();

        await source.MoveAsync(destinationFileSystem.GetDirectory("/archive"));

        Assert.False(source.Exists);
        Assert.True(destinationFileSystem.GetDirectory("/archive").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_DirectoryOperationFails_MarksBothLinksForRefreshAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetDirectory("/reports");
        source.GetFile("summary.txt").WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveDirectory;

        await Assert.ThrowsAsync<IOException>(() => source.MoveAsync(fileSystem.GetDirectory("/archive")));
        Assert.True(source.Exists);
    }

    #endregion

    #region File conflicts, asynchronously

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_FileConflictChangeSourceName_CreatesSiblingAsync()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        await source.CopyAsync(destination, FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("old", destination.ReadAllText());
        var siblings = destination.Parent!.GetFiles();
        Assert.Contains(siblings, f => f.FullName != destination.FullName && f.ReadAllText() == "new");
    }

    [Fact]
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public async Task CopyAsync_FileOntoDirectoryPathConflictOverwrite_ThrowsIOExceptionAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        fileSystem.GetDirectory("/archive").Create();

        await Assert.ThrowsAsync<IOException>(() => source.CopyAsync(fileSystem.GetFile("/archive"), FileSystemConflictResolveMode.Overwrite));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_EmptyDirectoryDestinationPathHoldsFile_ReplacesIt()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.Create();
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        source.SyncWith(fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);

        var result = fileSystem.GetDirectory("/archive");
        Assert.True(result.Exists);
        Assert.False(result.ExistsAsDifferentResource);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_EmptyDirectoryDestinationPathHoldsFile_ReplacesItAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetDirectory("/reports");
        source.Create();
        fileSystem.GetFile("/archive").WriteAllText("occupied");

        await source.SyncWithAsync(fileSystem.GetDirectory("/archive"), FileSystemSynchronizeMode.OneWay);

        var result = fileSystem.GetDirectory("/archive");
        Assert.True(result.Exists);
        Assert.False(result.ExistsAsDifferentResource);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_FileDestinationPathHoldsDirectory_ReplacesIt()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        fileSystem.GetDirectory("/archive").Create();

        source.SyncWith(fileSystem.GetFile("/archive"), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.Equal("content", fileSystem.GetFile("/archive").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_FileDestinationPathHoldsDirectory_ReplacesItAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        fileSystem.GetDirectory("/archive").Create();

        await source.SyncWithAsync(fileSystem.GetFile("/archive"), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);

        Assert.Equal("content", fileSystem.GetFile("/archive").ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_FileOperationFails_MarksBothLinksForRefreshAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetFile("/report.txt");
        source.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveFile;

        await Assert.ThrowsAsync<IOException>(() => source.MoveAsync(fileSystem.GetFile("/archive.txt")));
        Assert.True(source.Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_FileToAnotherFileSystem_MovesContentAsync()
    {
        var sourceFileSystem = MemoryFileSystem.CreateMemory();
        var destinationFileSystem = MemoryFileSystem.CreateMemory();
        var source = sourceFileSystem.GetFile("/report.txt");
        source.WriteAllText("content");

        await source.MoveAsync(destinationFileSystem.GetFile("/archive.txt"));

        Assert.False(source.Exists);
        Assert.Equal("content", destinationFileSystem.GetFile("/archive.txt").ReadAllText());
    }

    #endregion

    #region SyncWith on the remaining overloads

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_IgnoredPaths_SkipsMatchingEntriesAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("a.txt").WriteAllText("a");
        source.GetFile("ignored.txt").WriteAllText("ignored");
        var destination = GetExistedDirectory(1);

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay, [source.GetFile("ignored.txt").FullName]);

        Assert.True(destination.GetFile("a.txt").Exists);
        Assert.False(destination.GetFile("ignored.txt").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_FileOntoDirectory_CopiesUnderTheSourceName()
    {
        var source = GetExistedFile();
        source.WriteAllText("content");
        var destination = GetExistedDirectory(1);

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", destination.GetFile(source.Name).ReadAllText());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_FileOntoFile_CopiesContent()
    {
        var source = GetExistedFile();
        source.WriteAllText("content");
        var destination = GetExistedDirectory(1).GetFile("target.txt");

        source.SyncWith((FileSystemStructureLink)destination, FileSystemSynchronizeMode.OneWay);

        Assert.Equal("content", destination.ReadAllText());
    }

    #endregion

    #region Helpers

    private static byte[] CreateContent(int length)
    {
        var content = new byte[length];
        for (var i = 0; i < length; i++)
            content[i] = (byte)(i % 251);

        return content;
    }

    private sealed class NonSeekableResourceLink(byte[] content) : IFileResourceLink
    {
        public FileSystem FileSystem => throw new NotSupportedException();
        public FileSystemLinkType Type => FileSystemLinkType.File;
        public string FullName => "/reports/measurements.bin";
        public string Name => "measurements.bin";
        public string NameWithoutExtension => "measurements";
        public string Extension => ".bin";
        public bool Exists => true;
        public DateTime? CreationTime => null;
        public DateTime? ModifyTime => null;
        public bool IsReadOnly => true;
        public bool CanRead => true;
        public bool CanWrite => false;
        public FileSystemLinkBag Bag => throw new NotSupportedException();
        public FileHash Hash => FileHash.Empty;
        public long Length => content.Length;
        public string? ContentPath => null;

        public Stream Read() => new NonSeekableStream(content);
        public Task<Stream> ReadAsync() => Task.FromResult(Read());

        public bool HasEqualContent(IFileResourceLink other) => throw new NotSupportedException();
        public Task<bool> HasEqualContentAsync(IFileResourceLink other) => throw new NotSupportedException();
        public void Delete() => throw new NotSupportedException();
        public Task DeleteAsync() => throw new NotSupportedException();
        public void LoadInfo() { }
        public Task LoadInfoAsync() => Task.CompletedTask;
        public void RefreshInfo() { }
        public Task RefreshInfoAsync() => Task.CompletedTask;
        public void DemandReadAccess() { }
        public void Refresh() => throw new NotSupportedException();
    }

    #endregion
}
