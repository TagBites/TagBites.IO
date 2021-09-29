using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(FileSystemStructureLink))]
    public class FileSystemStructureLinkTests : UnitTestBase
    {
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

        //[Theory]
        //[InlineData(FileSystemLinkType.Directory)]
        //[InlineData(FileSystemLinkType.File)]
        //[Trait("Category", nameof(FileSystemStructureLink.Parent))]
        //public void Parent_NonExistenceParent_NullResult(FileSystemLinkType linkType)
        //{
        //    //var link = DefaultFileSystem.GetDirectory(nameof(Parent_NonExistenceParent_NullResult));
        //    var link = GetFileSystemStructureLink(linkType);

        //    Assert.Null(link.Parent);
        //}
        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.Parent))]
        public void Parent_ValidParent_CorrectResult(FileSystemLinkType linkType)
        {
            var parentDirectory = GetDirectory(); ;
            var childDirectory = parentDirectory.GetDirectory("Child");

            Assert.Equal(parentDirectory, childDirectory.Parent);
        }

        #endregion

        #region ParentFullName

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.ParentFullName))]
        public void ParentFullName_NonExistenceParent_NullResult(FileSystemLinkType linkType)
        {
            //var directory = DefaultFileSystem.GetDirectory(nameof(ParentFullName_NonExistenceParent_NullResult));

            // Assert.Null(link.ParentFullName);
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

            Assert.Equal($"{link.FullName}/{child.Name}", child.FullName);
        }

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.FullName))]
        public void Name_OneDirectory_NameOfDirectory(FileSystemLinkType linkType)
        {
            //var directory = DefaultFileSystem.GetDirectory(nameof(Parent_NonExistenceParent_NullResult));

            //Assert.Equal(nameof(Parent_NonExistenceParent_NullResult), link.Name); ;
        }

        #endregion

        #region Name

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.Name))]
        public void Name_ParentChildDirectory_NameOfChildDirectory(FileSystemLinkType linkType)
        {
            //var (link, child) = GetParentChildPair(linkType);

            //var childName = "Child";
            //var directory = GetDirectory().GetDirectory(childName);

            //Assert.Equal(childName, link.Name);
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
            var now = DateTime.Now;
            var link = GetFileSystemStructureLink(linkType, true);

            var creationTime = link.CreationTime;
            if (!creationTime.HasValue)
                return;

            Assert.Equal(now.Date, creationTime.Value.Date);
            Assert.Equal(now.TimeOfDay.Hours, creationTime.Value.TimeOfDay.Hours);
            Assert.Equal(now.TimeOfDay.Minutes, creationTime.Value.TimeOfDay.Minutes);
            // Assert.Equal(link.CreationTime.Value.TimeOfDay.Seconds, now.TimeOfDay.Seconds);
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
            var now = DateTime.Now;
            var link = GetFileSystemStructureLink(linkType, true);

            if (link.ModifyTime.HasValue)
                Assert.True(now <= link.ModifyTime.Value && link.ModifyTime.Value <= now + TimeSpan.FromMinutes(1));
        }
        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
        public void CreationTimeModifyTime_ExistedNewDirectory_AreEqualResult(FileSystemLinkType linkType)
        {
            var link = GetFileSystemStructureLink(linkType, true);

            Assert.Equal(link.CreationTime, link.ModifyTime);
        }
        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.ModifyTime))]
        public void CreationTimeModifyTime_ExistedChangedDirectory_AreNotEqualResult(FileSystemLinkType linkType)
        {
            var link = GetFileSystemStructureLink(linkType, true);
            var metadata = new FileSystemLinkMetadata { LastWriteTime = DateTime.Now };

            if (link.FileSystem.SupportsLastWriteTimeMetadata)
            {
                link.UpdateMetadata(metadata);
                if (link.CreationTime.HasValue && link.ModifyTime.HasValue)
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
            if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
                return;

            var link = GetFileSystemStructureLink(linkType, true);
            link.UpdateMetadata(new FileSystemLinkMetadata() { IsReadOnly = true });

            Assert.True(link.IsReadOnly);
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
            if (link.FileSystem.SupportsIsReadOnlyMetadata)
            {
                link.UpdateMetadata(metadata);
                Assert.True(link.IsReadOnly);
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
            var metadata = new FileSystemLinkMetadata() { IsReadOnly = false };
            if (link.FileSystem.SupportsIsReadOnlyMetadata)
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
            link.Delete();

            Assert.False(link.Exists);
        }

        //[Theory]
        //[InlineData(FileSystemLinkType.Directory)]
        //[InlineData(FileSystemLinkType.File)]
        //[Trait("Category", nameof(FileSystemStructureLink.Delete))]
        //public void Delete_NotEmpty_ThrowsException(FileSystemLinkType linkType)
        //{
        //    var (directory, child) = GetParentChildPair(linkType);

        //    Assert.ThrowsAny<Exception>(() => directory.Delete());
        //}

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
            await link.DeleteAsync();

            Assert.False(link.Exists);
        }

        //[Theory]
        //[InlineData(FileSystemLinkType.Directory)]
        //[InlineData(FileSystemLinkType.File)]
        //[Trait("Category", nameof(FileSystemStructureLink.Delete))]
        //public async Task DeleteAsync_NotEmpty_ThrowsException(FileSystemLinkType linkType)
        //{
        //    var (link, child) = GetParentChildPair(linkType, true);

        //    await Assert.ThrowsAnyAsync<Exception>(() => link.DeleteAsync());
        //}

        #endregion

        #region UpdateMetadata

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
        public void UpdateMetadata_IsHiddenToTrue_TrueResult(FileSystemLinkType linkType)
        {
            if (!DefaultFileSystem.SupportsIsHiddenMetadata)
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

            if (link.FileSystem.SupportsIsHiddenMetadata)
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
            if (!DefaultFileSystem.SupportsIsReadOnlyMetadata)
                return;

            var link = GetFileSystemStructureLink(linkType, true);
            Assert.False(link.IsReadOnly);

            link.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
            Assert.True(link.IsReadOnly);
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

            if (link.FileSystem.SupportsIsHiddenMetadata)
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
            //var directory = GetTestDirectory(null, true);
            //var now = DateTime.Now;
            //link.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = now });

            //Assert.True(directory);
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

            if (DefaultFileSystem.SupportsIsHiddenMetadata)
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

            if (DefaultFileSystem.SupportsIsHiddenMetadata)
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

            if (DefaultFileSystem.SupportsIsReadOnlyMetadata)
            {
                await link.UpdateMetadataAsync(new FileSystemLinkMetadata { IsReadOnly = true });
                Assert.True(link.IsReadOnly);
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
            if (link.FileSystem.SupportsIsReadOnlyMetadata)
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
        public void UpdateMetadataAsync_UpdateLastWriteTime_CorrectResult(FileSystemLinkType linkType)
        {
            //var directory = GetTestDirectory(null, true);
            //var now = DateTime.Now;
            //link.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = now });

            //Assert.True(directory);
        }

        #endregion

        #region CreateWatcher

        // TODO verification test
        //[Theory]
        //[InlineData(FileSystemLinkType.Directory)]
        //[InlineData(FileSystemLinkType.File)]
        //[Trait("Category", nameof(FileSystemStructureLink.UpdateMetadata))]
        //public void CreateWatcher_NotExists_CorrectResult(FileSystemLinkType linkType)
        //{
        //    var link = GetFileSystemStructureLink(linkType);

        //    Assert.ThrowsAny<Exception>(() => link.CreateWatcher());
        //}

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

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.DemandReadAccess))]
        public void DemandReadAccess_FileSystemPermissionsNotSupported_ThrowsException(FileSystemLinkType linkType)
        {
            var link = GetFileSystemStructureLink(linkType, true);

            if (!DefaultFileSystem.SupportsFileSystemPermissions)
                Assert.Throws<IOException>(() => link.DemandReadAccess());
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
            if (link.FileSystem.SupportsIsReadOnlyMetadata)
            {
                link.UpdateMetadata(new FileSystemLinkMetadata { IsReadOnly = true });
                Assert.Throws<IOException>(() => link.DemandWriteAccess());
            }
        }

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.DemandWriteAccess))]
        public void DemandWriteAccess_FileSystemPermissionsNotSupported_ThrowsException(FileSystemLinkType linkType)
        {
            var link = GetFileSystemStructureLink(linkType, true);

            if (!DefaultFileSystem.SupportsFileSystemPermissions)
                Assert.Throws<IOException>(() => link.DemandWriteAccess());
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

            Assert.Throws<NullReferenceException>(() => link.IsParentOf(null));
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
            var (directory, child) = GetParentChildPair(linkType);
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

            Assert.Throws<NullReferenceException>(() => link.GetRelativeNameTo(null));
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

        #endregion

        #region Operators

        [Theory]
        [InlineData(FileSystemLinkType.Directory)]
        [InlineData(FileSystemLinkType.File)]
        [Trait("Category", nameof(FileSystemStructureLink.Equals))]
        public void OperatorEquals_Null_FalseResult(FileSystemLinkType linkType)
        {
            var link = GetFileSystemStructureLink(linkType);
            var result = link == null;

            Assert.False(result);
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
            var result = link != null;

            Assert.True(result);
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

        private FileSystemStructureLink GetFileSystemStructureLink(FileSystemLinkType linkType, bool exists = false)
        {
            if (linkType == FileSystemLinkType.Directory)
                return exists ? GetExistedDirectory() : GetDirectory();
            else if (linkType == FileSystemLinkType.File)
                return exists ? GetExistedFile() : GetFile();

            return null;
        }
        private (DirectoryLink, FileSystemStructureLink) GetParentChildPair(FileSystemLinkType linkType, bool exists = false)
        {
            var parent = exists ? GetExistedDirectory() : GetDirectory();
            var child = linkType == FileSystemLinkType.Directory ? parent.GetDirectory("Child") : (FileSystemStructureLink)parent.GetFile("Child");

            return (parent, child);
        }


        #endregion
    }
}
