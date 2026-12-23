using System.Text;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileVersionLink))]
public class FileVersionLinkTests : UnitTestBase
{
    #region Unsupported file system

    [Fact]
    public void GetHistoryVersions_UnsupportedFileSystem_ThrowsNotSupportedException()
    {
        var file = GetExistedFile();

        Assert.Throws<NotSupportedException>(() => file.GetHistoryVersions());
    }

    [Fact]
    public async Task GetHistoryVersionsAsync_UnsupportedFileSystem_ThrowsNotSupportedException()
    {
        var file = GetExistedFile();

        await Assert.ThrowsAsync<NotSupportedException>(() => file.GetHistoryVersionsAsync());
    }

    #endregion

    #region GetHistoryVersions

    [Fact]
    public void GetHistoryVersions_NeverOverwritten_ReturnsEmpty()
    {
        var file = CreateFile("first");

        Assert.Empty(file.GetHistoryVersions());
    }

    [Fact]
    public void GetHistoryVersions_Overwritten_ReturnsPreviousContent()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        var versions = file.GetHistoryVersions();

        Assert.Single(versions);
        Assert.Equal("first", ReadAllText(versions[0]));
        Assert.Equal("second", file.ReadAllText());
    }

    [Fact]
    public void GetHistoryVersions_OverwrittenTwice_ReturnsBothVersions()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        file.WriteAllText("third");

        var versions = file.GetHistoryVersions();

        Assert.Equal(2, versions.Count);
        Assert.Equal(["first", "second"], versions.Select(ReadAllText));
    }

    [Fact]
    public async Task GetHistoryVersionsAsync_Overwritten_ReturnsPreviousContentAsync()
    {
        var file = CreateFile("first");
        await file.WriteAllTextAsync("second");

        var versions = await file.GetHistoryVersionsAsync();

        Assert.Single(versions);
        Assert.Equal("first", await ReadAllTextAsync(versions[0]));
    }

    [Fact]
    public void GetHistoryVersions_OtherFile_DoesNotSeeVersions()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        var other = file.FileSystem.GetFile("/other.txt");
        other.WriteAllText("content");

        Assert.Empty(other.GetHistoryVersions());
    }

    #endregion

    #region Properties

    [Fact]
    public void Properties_DelegateToSourceFile()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        Assert.Same(file, version.Source);
        Assert.Equal(file.FullName, version.FullName);
        Assert.Equal(file.Name, version.Name);
        Assert.Equal(file.NameWithoutExtension, version.NameWithoutExtension);
        Assert.Equal(file.Extension, version.Extension);
        Assert.Equal(FileSystemLinkType.FileVersion, version.Type);
        Assert.Same(file.FileSystem, version.FileSystem);
    }

    [Fact]
    public void Properties_DescribeStoredVersion()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        Assert.True(version.Exists);
        Assert.True(version.IsReadOnly);
        Assert.Equal(5, version.Length);
        Assert.Equal(version.ModifyTime, version.CreationTime);
    }

    [Fact]
    public void Bag_IsIndependentOfSourceFile()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        version.Bag["key"] = "value";

        Assert.Equal("value", version.Bag["key"]);
        Assert.Null(file.Bag["key"]);
    }

    [Fact]
    public void ToString_ContainsPathAndModifyTime()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        Assert.StartsWith(version.FullName, version.ToString());
    }

    #endregion

    #region Access

    [Fact]
    public void CanRead_FollowsHistoryOperations()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        Assert.True(version.CanRead);

        operations.ReadAccess = false;

        Assert.False(version.CanRead);
    }

    [Fact]
    public void CanWrite_FollowsHistoryOperations()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];

        Assert.True(version.CanWrite);

        operations.WriteAccess = false;

        Assert.False(version.CanWrite);
    }

    [Fact]
    public void Read_WithoutReadAccess_ThrowsIOException()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.ReadAccess = false;

        Assert.Throws<IOException>(() => version.Read());
    }

    [Fact]
    public async Task ReadAsync_WithoutReadAccess_ThrowsIOExceptionAsync()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.ReadAccess = false;

        await Assert.ThrowsAsync<IOException>(() => version.ReadAsync());
    }

    [Fact]
    public void Delete_WithoutWriteAccess_ThrowsIOException()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.WriteAccess = false;

        Assert.Throws<IOException>(() => version.Delete());
        Assert.Single(file.GetHistoryVersions());
    }

    [Fact]
    public async Task DeleteAsync_WithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.WriteAccess = false;

        await Assert.ThrowsAsync<IOException>(() => version.DeleteAsync());
        Assert.Single(file.GetHistoryVersions());
    }

    [Fact]
    public void Restore_WithoutReadAccess_ThrowsIOException()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.ReadAccess = false;

        Assert.Throws<IOException>(() => version.Restore());
        Assert.Equal("second", file.ReadAllText());
    }

    [Fact]
    public async Task RestoreAsync_WithoutReadAccess_ThrowsIOExceptionAsync()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.ReadAccess = false;

        await Assert.ThrowsAsync<IOException>(() => version.RestoreAsync());
        Assert.Equal("second", file.ReadAllText());
    }

    [Fact]
    public void Restore_ReadonlySource_ThrowsWithoutReadingTheVersion()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        file.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });

        var readCount = operations.ReadFileVersionCount;

        Assert.Throws<IOException>(() => version.Restore());
        Assert.Equal(readCount, operations.ReadFileVersionCount);
    }

    [Fact]
    public async Task RestoreAsync_ReadonlySource_ThrowsWithoutReadingTheVersionAsync()
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        file.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });

        var readCount = operations.ReadFileVersionCount;

        await Assert.ThrowsAsync<IOException>(() => version.RestoreAsync());
        Assert.Equal(readCount, operations.ReadFileVersionCount);
    }

    [Fact]
    public void DemandReadAccess_WithAccess_DoesNotThrow()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        file.GetHistoryVersions()[0].DemandReadAccess();
    }

    #endregion

    #region Read and restore

    [Fact]
    public void Read_ReturnsVersionContent()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        Assert.Equal("first", ReadAllText(file.GetHistoryVersions()[0]));
    }

    [Fact]
    public async Task ReadAsync_ReturnsVersionContentAsync()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        Assert.Equal("first", await ReadAllTextAsync(file.GetHistoryVersions()[0]));
    }

    [Fact]
    public void Restore_OverwritesSourceWithVersionContent()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        file.GetHistoryVersions()[0].Restore();

        Assert.Equal("first", file.ReadAllText());
    }

    [Fact]
    public async Task RestoreAsync_OverwritesSourceWithVersionContentAsync()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        await file.GetHistoryVersions()[0].RestoreAsync();

        Assert.Equal("first", file.ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Restore_VersionEndsBeforeItsLength_KeepsTheFileAsync(bool async)
    {
        var file = CreateFile("first", out var operations);
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.ReadableVersionLength = 3;

        await Assert.ThrowsAsync<IOException>(() => async ? version.RestoreAsync() : Task.Run(version.Restore));

        Assert.Equal("second", file.ReadAllText());
    }

    [Fact]
    public void Restore_StoresOverwrittenContentAsNewVersion()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        file.GetHistoryVersions()[0].Restore();

        Assert.Equal(["first", "second"], file.GetHistoryVersions().Select(ReadAllText));
    }

    [Fact]
    public void HasEqualContent_SameContent_ReturnsTrue()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        file.WriteAllText("first");

        var versions = file.GetHistoryVersions();

        Assert.True(versions[0].HasEqualContent(file));
        Assert.False(versions[1].HasEqualContent(file));
    }

    #endregion

    #region Delete

    [Fact]
    public void Delete_RemovesVersionFromHistory()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        file.WriteAllText("third");

        file.GetHistoryVersions()[0].Delete();

        Assert.Equal(["second"], file.GetHistoryVersions().Select(ReadAllText));
    }

    [Fact]
    public async Task DeleteAsync_RemovesVersionFromHistoryAsync()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        file.WriteAllText("third");

        await file.GetHistoryVersions()[0].DeleteAsync();

        Assert.Equal(["second"], file.GetHistoryVersions().Select(ReadAllText));
    }

    [Fact]
    public void Delete_LeavesSourceFileUntouched()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        file.GetHistoryVersions()[0].Delete();

        Assert.True(file.Exists);
        Assert.Equal("second", file.ReadAllText());
    }

    #endregion

    #region Equality

    [Fact]
    public void Equals_SameFileAndModifyTime_ReturnsTrue()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");

        var first = file.GetHistoryVersions()[0];
        var second = file.GetHistoryVersions()[0];

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentModifyTime_ReturnsFalse()
    {
        var file = CreateFile("first");
        file.WriteAllText("second");
        file.WriteAllText("third");

        var versions = file.GetHistoryVersions();

        Assert.NotEqual(versions[0], versions[1]);
        Assert.True(versions[0] != versions[1]);
    }

    #endregion

    private static FileLink CreateFile(string content) => CreateFile(content, out _);
    private static FileLink CreateFile(string content, out VersioningFileSystemOperations operations)
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out operations);

        var file = fileSystem.GetFile("/file.txt");
        file.WriteAllText(content);

        return file;
    }

    private static string ReadAllText(FileVersionLink version)
    {
        using var stream = version.Read();
        using var reader = new StreamReader(stream, Encoding.UTF8);

        return reader.ReadToEnd();
    }
    private static async Task<string> ReadAllTextAsync(FileVersionLink version)
    {
        await using var stream = await version.ReadAsync();
        using var reader = new StreamReader(stream, Encoding.UTF8);

        return await reader.ReadToEndAsync();
    }
}
