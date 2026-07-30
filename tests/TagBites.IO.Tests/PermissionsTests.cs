using System.IO;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystem.SupportsPermissions))]
public class PermissionsTests
{
    #region Parent directory

    [Fact]
    public void Write_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/new.txt").WriteAllText("content"));
    }

    [Fact]
    public async Task WriteAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/new.txt").WriteAllTextAsync("content"));
    }

    [Fact]
    public void OpenWrite_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() =>
        {
            using var stream = fileSystem.GetFile("/parent/new.txt").OpenWrite();
        });
    }

    [Fact]
    public async Task OpenWriteAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(async () =>
        {
            using var stream = await fileSystem.GetFile("/parent/new.txt").OpenWriteAsync();
        });
    }

    [Fact]
    public void DeleteFile_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").Delete());
    }

    [Fact]
    public async Task DeleteFileAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").DeleteAsync());
    }

    [Fact]
    public void CreateDirectory_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() => fileSystem.GetDirectory("/parent/new").Create());
    }

    [Fact]
    public async Task CreateDirectoryAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetDirectory("/parent/new").CreateAsync());
    }

    [Fact]
    public void DeleteDirectory_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() => fileSystem.GetDirectory("/parent/directory").Delete());
    }

    [Fact]
    public async Task DeleteDirectoryAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetDirectory("/parent/directory").DeleteAsync());
    }

    #endregion

    #region Link itself

    [Fact]
    public void Read_WithoutReadAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.ReadDenied.Add("/parent/file.txt");

        using var stream = new MemoryStream();

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").Read(stream));
    }

    [Fact]
    public async Task ReadAsync_WithoutReadAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.ReadDenied.Add("/parent/file.txt");

        using var stream = new MemoryStream();

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").ReadAsync(stream));
    }

    [Fact]
    public async Task OpenWriteAsync_FileWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent/file.txt");

        await Assert.ThrowsAsync<IOException>(async () =>
        {
            using var stream = await fileSystem.GetFile("/parent/file.txt").OpenWriteAsync();
        });
    }

    #endregion

    #region UpdateMetadata

    [Fact]
    public void UpdateMetadata_LinkWithoutReadAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.ReadDenied.Add("/parent/file.txt");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true }));
    }

    [Fact]
    public async Task UpdateMetadataAsync_LinkWithoutReadAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.ReadDenied.Add("/parent/file.txt");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true }));
    }

    [Fact]
    public void UpdateMetadata_ParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true }));
    }

    [Fact]
    public async Task UpdateMetadataAsync_ParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/parent");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true }));
    }

    #endregion

    #region Transfer destination

    [Fact]
    public void MoveFile_DestinationWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target/moved.txt");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").Move(fileSystem.GetFile("/target/moved.txt")));
    }

    [Fact]
    public async Task MoveFileAsync_DestinationWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target/moved.txt");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").MoveAsync(fileSystem.GetFile("/target/moved.txt")));
    }

    [Fact]
    public void MoveFile_DestinationParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target");

        Assert.Throws<IOException>(() => fileSystem.GetFile("/parent/file.txt").Move(fileSystem.GetFile("/target/moved.txt")));
    }

    [Fact]
    public async Task MoveFileAsync_DestinationParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetFile("/parent/file.txt").MoveAsync(fileSystem.GetFile("/target/moved.txt")));
    }

    [Fact]
    public void MoveDirectory_DestinationWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target/moved");

        Assert.Throws<IOException>(() => fileSystem.GetDirectory("/parent/directory").Move(fileSystem.GetDirectory("/target/moved")));
    }

    [Fact]
    public async Task MoveDirectoryAsync_DestinationWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target/moved");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetDirectory("/parent/directory").MoveAsync(fileSystem.GetDirectory("/target/moved")));
    }

    [Fact]
    public void MoveDirectory_DestinationParentWithoutWriteAccess_ThrowsIOException()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target");

        Assert.Throws<IOException>(() => fileSystem.GetDirectory("/parent/directory").Move(fileSystem.GetDirectory("/target/moved")));
    }

    [Fact]
    public async Task MoveDirectoryAsync_DestinationParentWithoutWriteAccess_ThrowsIOExceptionAsync()
    {
        var fileSystem = CreateFileSystem(out var operations);
        operations.WriteDenied.Add("/target");

        await Assert.ThrowsAsync<IOException>(() => fileSystem.GetDirectory("/parent/directory").MoveAsync(fileSystem.GetDirectory("/target/moved")));
    }

    #endregion

    #region Access granted

    [Fact]
    public void Write_NothingDenied_Succeeds()
    {
        var fileSystem = CreateFileSystem(out _);

        fileSystem.GetFile("/parent/new.txt").WriteAllText("content");

        Assert.Equal("content", fileSystem.GetFile("/parent/new.txt").ReadAllText());
    }

    [Fact]
    public void UpdateMetadata_NothingDenied_Succeeds()
    {
        var fileSystem = CreateFileSystem(out _);

        fileSystem.GetFile("/parent/file.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true });

        Assert.True(fileSystem.GetFile("/parent/file.txt").IsHidden);
    }

    [Fact]
    public void MoveFile_NothingDenied_Succeeds()
    {
        var fileSystem = CreateFileSystem(out _);

        fileSystem.GetFile("/parent/file.txt").Move(fileSystem.GetFile("/target/moved.txt"));

        Assert.False(fileSystem.GetFile("/parent/file.txt").Exists);
        Assert.Equal("content", fileSystem.GetFile("/target/moved.txt").ReadAllText());
    }

    #endregion

    private static FileSystem CreateFileSystem(out PermissionFileSystemOperations operations)
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out operations);

        fileSystem.GetFile("/parent/file.txt").WriteAllText("content");
        fileSystem.GetDirectory("/parent/directory").Create();
        fileSystem.GetDirectory("/target").Create();

        return fileSystem;
    }
}
