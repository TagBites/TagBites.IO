using System.Runtime.CompilerServices;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemStructureLink))]
public abstract class FileSystemStructureLinkTests : UnitTestBase
{
    protected FileSystemStructureLinkTests() { }
    protected FileSystemStructureLinkTests(FileSystem fileSystem) : base(fileSystem) { }

    #region FileSystem

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.FileSystem))]
    public void FileSystem_Valid_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Equal(DefaultFileSystem, link.FileSystem);
    }

    #endregion

    #region Type

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Type))]
    public void Type_Valid_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Equal(linkType, link.Type);
    }

    #endregion

    #region Parent

    [Fact]
    [Trait("Category", nameof(FileSystemStructureLink.Parent))]
    public void Parent_RootDirectory_NullResult()
    {
        // Only the root directory lacks a parent - Local roots are covered by PathTests.
        if (DefaultFileSystem == FileSystem.Local)
            return;

        var root = DefaultFileSystem.GetDirectory("/");

        Assert.Null(root.Parent);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Parent))]
    public void Parent_ValidParent_CorrectResult(FileSystemLinkType linkType)
    {
        var (parent, child) = GetParentChildPair(linkType);

        Assert.Equal(parent, child.Parent);
    }

    #endregion

    #region ParentFullName

    [Fact]
    [Trait("Category", nameof(FileSystemStructureLink.ParentFullName))]
    public void ParentFullName_RootDirectory_NullResult()
    {
        // See Parent_RootDirectory_NullResult for why this only applies to Directory and skips Local.
        if (DefaultFileSystem == FileSystem.Local)
            return;

        var root = DefaultFileSystem.GetDirectory("/");

        Assert.Null(root.ParentFullName);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ParentFullName))]
    public void ParentFullName_ValidParent_CorrectResult(FileSystemLinkType linkType)
    {
        var (directory, child) = GetParentChildPair(linkType, true);

        Assert.Equal(directory.FullName, child.ParentFullName);
    }

    #endregion

    #region FullName

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.FullName))]
    public void FullName_Valid_CorrectResult(FileSystemLinkType linkType)
    {
        var (link, child) = GetParentChildPair(linkType);

        Assert.StartsWith(link.FullName, child.FullName);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.FullName))]
    public void Name_OneDirectory_NameOfDirectory(FileSystemLinkType linkType)
    {
        var parent = GetDirectory();
        const string name = "Item";
        var link = linkType == FileSystemLinkType.Directory
            ? (FileSystemStructureLink)parent.GetDirectory(name)
            : parent.GetFile(name);

        Assert.Equal(name, link.Name);
    }

    #endregion

    #region Name

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Name))]
    public void Name_ParentChildDirectory_NameOfChildDirectory(FileSystemLinkType linkType)
    {
        var (_, child) = GetParentChildPair(linkType);

        Assert.Equal("Child", child.Name);
    }

    #endregion

    #region ExistsAsDifferentResource

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ExistsAsDifferentResource))]
    public void ExistsAsDifferentResource_Valid_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.False(link.ExistsAsDifferentResource);
    }

    #endregion

    #region Exists

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Exists))]
    public void Exists_RealNonExists_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Exists))]
    public void Exists_RealExists_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        Assert.True(link.Exists);
    }

    #endregion

    #region CreationTime

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CreationTime))]
    public void CreationTime_NonCreated_NullResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Null(link.CreationTime);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CreationTime))]
    public void CreationTime_Valid_CorrectResult(FileSystemLinkType linkType)
    {
        // SFTP (protocol v3, used by SSH.NET) has no creation-time attribute at all - only atime/mtime.
        if (DefaultFileSystem.Kind == "sftp")
            return;

        var link = GetFileSystemStructureLink(linkType, true);

        Assert.NotNull(link.CreationTime);
    }

    #endregion

    #region ModifyTime

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
    public void ModifyTime_NonCreated_NullResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Null(link.ModifyTime);
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
    public void ModifyTime_Valid_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        Assert.NotNull(link.ModifyTime);
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
    public void CreationTimeModifyTime_ExistedNewDirectory_AreEqualResult(FileSystemLinkType linkType)
    {
        // SFTP (protocol v3, used by SSH.NET) has no creation-time attribute at all - only atime/mtime.
        if (DefaultFileSystem.Kind == "sftp")
            return;

        var link = GetFileSystemStructureLink(linkType, true);

        Assert.NotNull(link.CreationTime);
        Assert.NotNull(link.ModifyTime);

        // Creation and write are separate operations, so their timestamps can land on different ticks.
        var difference = (link.ModifyTime!.Value - link.CreationTime!.Value).Duration();
        Assert.True(difference < TimeSpan.FromSeconds(1), $"Creation time {link.CreationTime} and modify time {link.ModifyTime} differ by {difference}.");
    }
    [Theory]
    // TODO no Directory case - File.SetLastWriteTime throws on a directory handle on Windows.
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
    public void CreationTimeModifyTime_ExistedChangedDirectory_AreNotEqualResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata = new FileSystemLinkMetadata { LastWriteTime = DateTime.Now };

        if (link.FileSystem.SupportsLastWriteTimeAttributes)
        {
            link.UpdateMetadata(metadata);
            if (link is { CreationTime: not null, ModifyTime: not null })
                Assert.True(link.CreationTime <= link.ModifyTime);
        }
        else
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata));
    }

    #endregion

    #region IsReadOnly

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.IsReadOnly))]
    public void IsReadOnly_Default_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.False(link.IsReadOnly);
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.IsReadOnly))]
    public void IsReadOnly_UpdatedToTrueValue_TrueResult(FileSystemLinkType linkType)
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var link = GetFileSystemStructureLink(linkType, true);
        link.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });

        Assert.Equal(!IsLocalDirectory(link), link.IsReadOnly);
    }

    #endregion

    #region CanRead

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CanRead))]
    public void CanRead_NotExisted_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.False(link.CanRead);
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CanRead))]
    public void CanRead_Existed_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        Assert.True(link.CanRead);
    }

    #endregion

    #region  CanWrite

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CanWrite))]
    public void CanWrite_Default_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.True(link.CanWrite);
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CanWrite))]
    public void CanWrite_IsReadonly_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata = new FileSystemLinkMetadata { IsReadOnly = true };
        if (link.FileSystem.SupportsReadOnlyAttribute)
        {
            link.UpdateMetadata(metadata);
            Assert.Equal(!IsLocalDirectory(link), link.IsReadOnly);
            Assert.Equal(IsLocalDirectory(link), link.CanWrite);
        }
        else
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata));
    }
    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CanWrite))]
    public void CanWrite_IsNotReadonly_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata = new FileSystemLinkMetadata { IsReadOnly = false };
        if (link.FileSystem.SupportsReadOnlyAttribute)
        {
            link.UpdateMetadata(metadata);
            Assert.False(link.IsReadOnly);
        }
        else
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata));
    }

    #endregion


    #region Delete

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public void Delete_NotExisted_NotExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        link.Delete();

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public void Delete_Existed_NotExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        link.Delete();

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public void Delete_Empty_NonExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        // GetFileSystemStructureLink writes content into a file.
        if (link is FileLink file)
            file.WriteAllText(string.Empty);

        link.Delete();

        Assert.False(link.Exists);
    }

    #endregion

    #region DeleteAsync

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public async Task DeleteAsync_NotExisted_NotExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        await link.DeleteAsync();
        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public async Task DeleteAsync_Existed_NotExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        await link.DeleteAsync();

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Delete))]
    public async Task DeleteAsync_Empty_NonExistedResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        if (link is FileLink file)
            await file.WriteAllTextAsync(string.Empty);

        await link.DeleteAsync();

        Assert.False(link.Exists);
    }

    #endregion

    #region UpdateMetadata

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void UpdateMetadata_IsHiddenToTrue_TrueResult(FileSystemLinkType linkType)
    {
        if (!DefaultFileSystem.SupportsHiddenAttribute)
            return;

        var link = GetFileSystemStructureLink(linkType, true);
        Assert.False(link.IsHidden);

        link.UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true });
        Assert.True(link.IsHidden);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void UpdateMetadata_IsHiddenToFalse_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata1 = new FileSystemLinkMetadata { IsHidden = true };
        var metadata2 = new FileSystemLinkMetadata { IsHidden = false };

        if (link.FileSystem.SupportsHiddenAttribute)
        {
            link.UpdateMetadata(metadata1);
            link.UpdateMetadata(metadata2);
            Assert.False(link.IsHidden);
        }
        else
        {
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata1));
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata2));
        }
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void UpdateMetadata_IsReadOnlyToTrue_TrueResult(FileSystemLinkType linkType)
    {
        if (!DefaultFileSystem.SupportsReadOnlyAttribute)
            return;

        var link = GetFileSystemStructureLink(linkType, true);
        Assert.False(link.IsReadOnly);

        link.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
        Assert.Equal(!IsLocalDirectory(link), link.IsReadOnly);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void UpdateMetadata_IsReadOnlyToFalse_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata1 = new FileSystemLinkMetadata { IsReadOnly = true };
        var metadata2 = new FileSystemLinkMetadata { IsReadOnly = false };

        if (link.FileSystem.SupportsReadOnlyAttribute)
        {
            link.UpdateMetadata(metadata1);
            link.UpdateMetadata(metadata2);
            Assert.False(link.IsReadOnly);
        }
        else
        {
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata1));
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata2));
        }
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void UpdateMetadata_UpdateLastWriteTime_CorrectResult(FileSystemLinkType linkType)
    {
        if (!DefaultFileSystem.SupportsLastWriteTimeAttributes)
            return;

        // Local denies FILE_WRITE_ATTRIBUTES on directory handles in this environment.
        if (DefaultFileSystem == FileSystem.Local && linkType == FileSystemLinkType.Directory)
            return;

        // vsftpd doesn't support the MFMT command for directories, only files.
        if (DefaultFileSystem.Kind == "ftp" && linkType == FileSystemLinkType.Directory)
            return;

        var link = GetFileSystemStructureLink(linkType, true);
        var newModifyTime = new DateTime(2020, 1, 2, 3, 4, 0);

        link.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = newModifyTime });

        Assert.Equal(newModifyTime, link.ModifyTime);
    }

    #endregion

    #region UpdateMetadataAsync

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public async Task UpdateMetadataAsync_IsHiddenToTrue_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        Assert.False(link.IsHidden);

        if (DefaultFileSystem.SupportsHiddenAttribute)
        {
            await link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true });
            Assert.True(link.IsHidden);
        }
        else
            await Assert.ThrowsAsync<NotSupportedException>(() => link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true }));
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public async Task UpdateMetadataAsync_IsHiddenToFalse_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);

        if (DefaultFileSystem.SupportsHiddenAttribute)
        {
            await link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true });
            await link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = false });
        }

        Assert.False(link.IsHidden);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public async Task UpdateMetadataAsync_IsReadOnlyToTrue_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        Assert.False(link.IsReadOnly);

        if (DefaultFileSystem.SupportsReadOnlyAttribute)
        {
            await link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });
            Assert.Equal(!IsLocalDirectory(link), link.IsReadOnly);
        }
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public async Task UpdateMetadataAsync_IsReadOnlyToFalse_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var metadata1 = new FileSystemLinkMetadata { IsReadOnly = true };
        var metadata2 = new FileSystemLinkMetadata { IsReadOnly = false };
        if (link.FileSystem.SupportsReadOnlyAttribute)
        {
            await link.UpdateMetadataAsync(metadata1);
            await link.UpdateMetadataAsync(metadata2);
            Assert.False(link.IsReadOnly);
        }
        else
        {
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata1));
            Assert.ThrowsAny<NotSupportedException>(() => link.UpdateMetadata(metadata2));
        }
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public async Task UpdateMetadataAsync_UpdateLastWriteTime_CorrectResult(FileSystemLinkType linkType)
    {
        if (!DefaultFileSystem.SupportsLastWriteTimeAttributes)
            return;

        // See UpdateMetadata_UpdateLastWriteTime_CorrectResult for why Local/Ftp skip Directory.
        if (DefaultFileSystem == FileSystem.Local && linkType == FileSystemLinkType.Directory)
            return;
        if (DefaultFileSystem.Kind == "ftp" && linkType == FileSystemLinkType.Directory)
            return;

        var link = GetFileSystemStructureLink(linkType, true);
        var newModifyTime = new DateTime(2020, 1, 2, 3, 4, 0);

        await link.UpdateMetadataAsync(new FileSystemLinkMetadata { LastWriteTime = newModifyTime });

        Assert.Equal(newModifyTime, link.ModifyTime);
    }

    #endregion

    #region CreateWatcher

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.CreateWatcher))]
    public void CreateWatcher_NotExists_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        // Local wraps System.IO.FileSystemWatcher, which needs the path to exist.
        if (DefaultFileSystem == FileSystem.Local)
        {
            Assert.ThrowsAny<Exception>(() => link.CreateWatcher());
            return;
        }

        using var watcher = link.CreateWatcher();

        Assert.NotNull(watcher);
        Assert.Same(watcher.Link, link);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
    public void CreateWatcher_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        var watcher = link.CreateWatcher();

        Assert.NotNull(watcher);
        Assert.Same(watcher.Link, link);
    }

    #endregion

    #region  Refresh

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.LoadInfo))]
    public void LoadInfo_AlreadyLoaded_DoesNotOverwriteCachedInfo(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        Assert.False(link.Exists); // first access lazily loads and caches "not found"

        CreateThroughDifferentLinkInstance(linkType, link.FullName);
        link.LoadInfo(); // no-op: info was already loaded once, so this must not refresh it

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.LoadInfoAsync))]
    public async Task LoadInfoAsync_AlreadyLoaded_DoesNotOverwriteCachedInfo(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        Assert.False(link.Exists);

        CreateThroughDifferentLinkInstance(linkType, link.FullName);
        await link.LoadInfoAsync();

        Assert.False(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.RefreshInfo))]
    public void RefreshInfo_PicksUpChangesMadeThroughAnotherLinkInstance(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        Assert.False(link.Exists); // cached as "not found"

        CreateThroughDifferentLinkInstance(linkType, link.FullName);
        Assert.False(link.Exists); // still stale until refreshed

        link.RefreshInfo();

        Assert.True(link.Exists);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.RefreshInfoAsync))]
    public async Task RefreshInfoAsync_PicksUpChangesMadeThroughAnotherLinkInstance(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        Assert.False(link.Exists);

        CreateThroughDifferentLinkInstance(linkType, link.FullName);
        await link.RefreshInfoAsync();

        Assert.True(link.Exists);
    }

    private void CreateThroughDifferentLinkInstance(FileSystemLinkType linkType, string fullName)
    {
        if (linkType == FileSystemLinkType.Directory)
            DefaultFileSystem.GetDirectory(fullName).Create();
        else
            DefaultFileSystem.GetFile(fullName).WriteAllText("test");
    }

    #endregion

    #region  DemandReadAccess

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    //[InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.DemandReadAccess))]
    public void DemandReadAccess_NotExists_ThrowsException(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Throws<DirectoryNotFoundException>(() => link.DemandReadAccess());
    }

    #endregion

    #region DemandWriteAccess

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.DemandWriteAccess))]
    public void DemandWriteAccess_IsReadonly_ThrowsException(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType, true);
        if (link.FileSystem.SupportsReadOnlyAttribute)
        {
            link.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });

            if (IsLocalDirectory(link))
                link.DemandWriteAccess();
            else
                Assert.Throws<IOException>(() => link.DemandWriteAccess());
        }
    }

    #endregion

    #region  IsParentOf

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.IsParentOf))]
    public void IsParentOf_Null_ThrowsException(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Throws<NullReferenceException>(() => link.IsParentOf(null!));
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.IsParentOf))]
    public void IsParentOf_Child_TrueResult(FileSystemLinkType linkType)
    {
        var (link, child) = GetParentChildPair(linkType);

        Assert.True(link.IsParentOf(child));
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.IsParentOf))]
    public void IsParentOf_NotChild_FalseResult(FileSystemLinkType linkType)
    {
        var (_, child) = GetParentChildPair(linkType);
        var otherDirectory = GetDirectory(1);

        Assert.False(otherDirectory.IsParentOf(child));
    }

    #endregion

    #region GetRelativeNameTo

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.GetRelativeNameTo))]
    public void GetRelativeNameTo_Null_ThrowsException(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.Throws<NullReferenceException>(() => link.GetRelativeNameTo(null!));
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.GetRelativeNameTo))]
    public void GetRelativeNameTo_Parent_CorrectResult(FileSystemLinkType linkType)
    {
        var (link, child) = GetParentChildPair(linkType);
        var result = child.GetRelativeNameTo(link);

        Assert.Equal(child.Name, result);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemStructureLink.GetRelativeNameTo))]
    public void GetRelativeNameTo_ParentSegmentLeadsOutside_NullResult()
    {
        var directory = GetDirectory();

        Assert.Null(directory.GetDirectory("../archive").GetRelativeNameTo(directory));
        Assert.Null(directory.GetFile("2026/../../summary.txt").GetRelativeNameTo(directory));
        Assert.NotNull(directory.GetFile("2026/../summary.txt").GetRelativeNameTo(directory));
    }

    #endregion

    #region Bag

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Bag))]
    public void Bag_RepeatedAccess_ReturnsSameInstance(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        var bag = link.Bag;

        Assert.Same(bag, link.Bag);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Bag))]
    public void Bag_StoredValue_IsNotSharedWithOtherLinkInstances(FileSystemLinkType linkType)
    {
        // Bag lives on the link object, not on the path - a second instance must not see the first one's values.
        var link = GetFileSystemStructureLink(linkType);
        link.Bag["key"] = "value";

        var sameLink = linkType == FileSystemLinkType.Directory
            ? (FileSystemStructureLink)DefaultFileSystem.GetDirectory(link.FullName)
            : DefaultFileSystem.GetFile(link.FullName);

        Assert.Null(sameLink.Bag["key"]);
    }

    #endregion

    #region ToString

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.ToString))]
    public void ToString_CorrectResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        var result = link.ToString();

        Assert.Equal(link.FullName, result);
    }

    #endregion

    #region Equals

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void Equals_Null_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        var result = link.Equals(null);

        Assert.False(result);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void Equals_Same_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        var link2 = link;
        var result = link.Equals(link2);

        Assert.True(result);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void Equals_SamePathDifferentInstance_TrueResult(FileSystemLinkType linkType)
    {
        // Links compare by value - same path, file system and type means equal.
        var link = GetFileSystemStructureLink(linkType);
        var sameLink = linkType == FileSystemLinkType.Directory
            ? (FileSystemStructureLink)DefaultFileSystem.GetDirectory(link.FullName)
            : DefaultFileSystem.GetFile(link.FullName);

        Assert.True(link.Equals(sameLink));
        Assert.Equal(link.GetHashCode(), sameLink.GetHashCode());
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void Equals_DifferentPath_FalseResult(FileSystemLinkType linkType)
    {
        var (_, link) = GetParentChildPair(linkType);
        var other = GetFileSystemStructureLink(linkType); // distinct path (different call site)

        Assert.False(link.Equals(other));
    }

    [Fact]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void Equals_SamePathDifferentType_FalseResult()
    {
        // A DirectoryLink and a FileLink pointing at the exact same path string must not be equal.
        var directory = GetDirectory();
        var file = DefaultFileSystem.GetFile(directory.FullName);

        Assert.False(directory.Equals(file));
    }

    #endregion

    #region Operators

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void OperatorEquals_Null_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.False(link == null);
        Assert.False(null == link);
        Assert.True(link != null);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void OperatorEquals_Same_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        var link2 = link;
        var result = link == link2;

        Assert.True(result);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void OperatorNotEquals_Null_TrueResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);

        Assert.NotNull(link);
    }

    [Theory]
    [InlineData(FileSystemLinkType.Directory)]
    [InlineData(FileSystemLinkType.File)]
    [Trait("Category", nameof(FileSystemStructureLink.Equals))]
    public void OperatorNotEquals_Same_FalseResult(FileSystemLinkType linkType)
    {
        var link = GetFileSystemStructureLink(linkType);
        var link2 = link;
        var result = link != link2;

        Assert.False(result);
    }

    #endregion

    #region Helpers

    // Windows does not treat the read-only attribute on a directory as a write restriction, so Local always reports false.
    private bool IsLocalDirectory(FileSystemStructureLink link) => DefaultFileSystem == FileSystem.Local && link.Type == FileSystemLinkType.Directory;

    private FileSystemStructureLink GetFileSystemStructureLink(FileSystemLinkType linkType, bool exists = false, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        return linkType switch
        {
            FileSystemLinkType.Directory => exists ? GetExistedDirectory(null, memberName, lineNumber) : GetDirectory(null, memberName, lineNumber),
            FileSystemLinkType.File => exists ? GetExistedFile(null, memberName, lineNumber) : GetFile(null, memberName, lineNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(linkType), linkType, null)
        };
    }
    private (DirectoryLink, FileSystemStructureLink) GetParentChildPair(FileSystemLinkType linkType, bool exists = false, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        var parent = exists ? GetExistedDirectory(null, memberName, lineNumber) : GetDirectory(null, memberName, lineNumber);
        var child = linkType == FileSystemLinkType.Directory ? parent.GetDirectory("Child") : (FileSystemStructureLink)parent.GetFile("Child");

        return (parent, child);
    }


    #endregion
}
