using System.IO;
using System.Text;
using TagBites.IO.Tests.Core;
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
        var source = GetDirectory(0).GetFile(GetName(0) + ".txt"); ;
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
        var source = await GetDirectory(0).GetFileAsync(GetName(0) + ".txt"); ;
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
    [Trait("Category", nameof(FileSystemConflictResolveMode))]
    public void Copy_ConflictResolveModeSkip_LeavesDestinationUntouched()
    {
        var source = GetExistedFile();
        source.WriteAllText("new");
        var destination = GetExistedFile(1);
        destination.WriteAllText("old");

        source.Copy(destination, FileSystemConflictResolveMode.Skip);

        Assert.Equal("old", destination.ReadAllText());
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
        if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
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
        if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
            return;

        var source = GetExistedFile();
        var destination = GetExistedFile(1);
        destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var attempts = new List<int>();
        source.Copy(destination, overwrite: true, exceptionResolver: (s, d, ex, attempt) =>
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
        if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
            return;

        var source = GetExistedFile();
        source.WriteAllText("new content");
        var destination = GetExistedFile(1);
        destination.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var lastAttempt = 0;
        source.Copy(destination, overwrite: true, exceptionResolver: (s, d, ex, attempt) =>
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
        if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
            return;

        var source = GetExistedFile();
        var destination = GetExistedFile(1);
        await destination.UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });
        if (!destination.IsReadOnly)
            return;

        var attempts = new List<int>();
        await source.CopyAsync(destination, overwrite: true, exceptionResolver: (s, d, ex, attempt) =>
        {
            attempts.Add(attempt);
            return FileSystemExceptionResolveMode.Skip;
        });

        Assert.Equal(new[] { 1 }, attempts);
    }

    #endregion
}
