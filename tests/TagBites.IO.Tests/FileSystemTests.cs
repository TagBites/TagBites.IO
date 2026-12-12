using TagBites.IO.Operations;
using System.Text;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystem))]
public class FileSystemTests
{
    #region GetExistingLink

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void GetExisting_NullOrEmptyRelativeFullName_ReturnNull(string? relativeName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetExisting(relativeName!));
    }

    [Fact]
    public void GetExisting_NonExistent_ReturnNull()
    {
        var result = FileSystem.Local.GetExisting("test");

        Assert.Null(result);
    }

    [Fact]
    public void GetExisting_ExistingFile_ReturnsFileLink()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("test.txt").WriteAllText("content");

        var result = fileSystem.GetExisting("test.txt");

        Assert.IsType<FileLink>(result);
        Assert.Equal(FileSystemLinkType.File, result.Type);
    }

    [Fact]
    public void GetExisting_ExistingDirectory_ReturnsDirectoryLink()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("test").Create();

        var result = fileSystem.GetExisting("test");

        Assert.IsType<DirectoryLink>(result);
        Assert.Equal(FileSystemLinkType.Directory, result.Type);
    }

    #endregion

    #region GetFile

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    //[InlineData(".")]
    public void GetFile_NullEmptyFullName_ThrowsException(string? fullName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetFile(fullName!));
    }

    [Fact]
    public void GetFile_CorrectResult()
    {
        var file = FileSystem.Local.GetFile("test");

        Assert.Equal("test", file.Name);
        Assert.Equal(FileSystemLinkType.File, file.Type);
        Assert.Same(FileSystem.Local, file.FileSystem);
    }

    #endregion

    #region GetDirectory

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    //[InlineData(".")]
    public void GetDirectory_NullEmptyFullName_ThrowsException(string? fullName)
    {
        Assert.Throws<ArgumentException>(() => FileSystem.Local.GetDirectory(fullName!));
    }

    [Fact]
    public void GetDirectory_CorrectResult()
    {
        var directory = FileSystem.Local.GetDirectory("test");

        Assert.Equal("test", directory.Name);
        Assert.Equal(FileSystemLinkType.Directory, directory.Type);
        Assert.Same(FileSystem.Local, directory.FileSystem);
    }

    #endregion

    #region CreateMemory

    [Fact]
    public void CreateMemory_Default_HasMemoryKindAndNullName()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();

        Assert.Equal(KnowFileSystemKind.Memory, fileSystem.Kind);
        Assert.Null(fileSystem.Name);
    }

    [Fact]
    public void CreateMemory_TwoInstances_AreIsolatedFromEachOther()
    {
        var first = MemoryFileSystem.CreateMemory();
        var second = MemoryFileSystem.CreateMemory();

        first.GetFile("a.txt").WriteAllText("content");

        Assert.True(first.GetFile("a.txt").Exists);
        Assert.False(second.GetFile("a.txt").Exists);
    }

    #endregion

    #region GetDirectoryName

    [Theory]
    [InlineData("/a/b/file.txt", "/a/b")]
    [InlineData("/a/b", "/a")]
    public void GetDirectoryName_UnixPath(string path, string expected)
    {
        Assert.Equal(expected, MemoryFileSystem.CreateMemory().GetDirectoryName(path));
    }

    [Theory]
    [InlineData("file.txt")]
    [InlineData("folder")]
    public void GetDirectoryName_RelativeRoot(string path)
    {
        Assert.Null(MemoryFileSystem.CreateMemory().GetDirectoryName(path));
    }

    [Fact]
    public void GetDirectoryName_Empty_ReturnsNull()
    {
        Assert.Null(MemoryFileSystem.CreateMemory().GetDirectoryName(string.Empty));
    }

    #endregion

    #region Capabilities

    [Fact]
    public void Memory_ReportsItsCapabilities()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();

        Assert.True(fileSystem.SupportsWriteOperations);
        Assert.True(fileSystem.SupportsSynchronousCalls);
        Assert.True(fileSystem.SupportsPermissions);
        Assert.False(fileSystem.SupportsWatcher);
    }

    [Fact]
    public void Memory_ReportsMetadataSupport()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();

        Assert.True(fileSystem.SupportsHiddenAttribute);
        Assert.True(fileSystem.SupportsReadOnlyAttribute);
        Assert.True(fileSystem.SupportsLastWriteTimeAttributes);
    }

    [Fact]
    public void Memory_ReportsConcurrentWriteSupport()
    {
        Assert.True(MemoryFileSystem.CreateMemory().SupportsConcurrentWriteOperations);
    }

    [Fact]
    public void ExclusiveWriteOperations_ReportedThroughTheFileSystem()
    {
        var operations = new PrefixFileSystemOperations { Features = FileSystemOperationsFeatures.HiddenAttribute | FileSystemOperationsFeatures.ReadOnlyAttribute | FileSystemOperationsFeatures.LastWriteTimeAttributes };
        var fileSystem = new FileSystem(operations);

        Assert.False(fileSystem.SupportsConcurrentWriteOperations);
    }

    [Fact]
    public void Features_Memory_ReportsEverythingItCanDo()
    {
        var features = MemoryFileSystem.CreateMemory().Features;

        Assert.Equal(
            FileSystemFeatures.HiddenAttribute
            | FileSystemFeatures.ReadOnlyAttribute
            | FileSystemFeatures.LastWriteTimeAttributes
            | FileSystemFeatures.WriteOperations
            | FileSystemFeatures.ConcurrentWriteOperations
            | FileSystemFeatures.Permissions
            | FileSystemFeatures.HierarchicalDirectories
            | FileSystemFeatures.SynchronousCalls
            | FileSystemFeatures.AsynchronousCalls
            | FileSystemFeatures.RootedPaths,
            features);
    }

    [Fact]
    public void Features_Always_ReportAsync()
    {
        Assert.True(new FileSystem(new PrefixFileSystemOperations { Features = default }).Features.HasFlag(FileSystemFeatures.AsynchronousCalls));
    }

    [Theory]
    [InlineData(FileSystemOperationsFeatures.HiddenAttribute, FileSystemFeatures.HiddenAttribute)]
    [InlineData(FileSystemOperationsFeatures.ReadOnlyAttribute, FileSystemFeatures.ReadOnlyAttribute)]
    [InlineData(FileSystemOperationsFeatures.LastWriteTimeAttributes, FileSystemFeatures.LastWriteTimeAttributes)]
    [InlineData(FileSystemOperationsFeatures.ConcurrentWriteOperations, FileSystemFeatures.ConcurrentWriteOperations)]
    public void Features_DeclaredByOperations_MapToTheFileSystem(FileSystemOperationsFeatures declared, FileSystemFeatures expected)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { Features = declared });

        Assert.Equal(expected, fileSystem.Features & expected);
        Assert.Equal(default, fileSystem.Features & ToOther(expected));
    }

    [Fact]
    public void Features_AsyncOnlyOperations_StillReportWhatTheyDeclare()
    {
        var operations = new FakeAsyncOperations { Features = FileSystemOperationsFeatures.HierarchicalDirectories | FileSystemOperationsFeatures.ConcurrentWriteOperations };

        var features = new FileSystem(operations).Features;

        Assert.True(features.HasFlag(FileSystemFeatures.HierarchicalDirectories));
        Assert.True(features.HasFlag(FileSystemFeatures.ConcurrentWriteOperations));
    }

    [Fact]
    public void Features_OperationsWithoutFeatureSupport_ReportNoOptionalFeature()
    {
        var fileSystem = new FileSystem(new ReadOnlyFileSystemOperations());

        Assert.Equal(FileSystemFeatures.SynchronousCalls | FileSystemFeatures.AsynchronousCalls, fileSystem.Features);
    }

    [Fact]
    public void Features_HierarchicalDirectories_ReportedThroughTheFileSystem()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(FileSystemOperationsFeatures.HierarchicalDirectories, out _);

        Assert.True(fileSystem.Features.HasFlag(FileSystemFeatures.HierarchicalDirectories));
    }

    [Fact]
    public void Features_WithoutHierarchicalDirectories_OmitsIt()
    {
        var fileSystem = PrefixFileSystemOperations.CreateFileSystem(default, out _);

        Assert.False(fileSystem.Features.HasFlag(FileSystemFeatures.HierarchicalDirectories));
    }

    [Fact]
    public void Features_WithoutWriteOperations_OmitsWrite()
    {
        Assert.False(new FileSystem(new ReadOnlyFileSystemOperations()).Features.HasFlag(FileSystemFeatures.WriteOperations));
    }

    private static FileSystemFeatures ToOther(FileSystemFeatures feature)
    {
        var all = FileSystemFeatures.HiddenAttribute
                  | FileSystemFeatures.ReadOnlyAttribute
                  | FileSystemFeatures.LastWriteTimeAttributes
                  | FileSystemFeatures.ConcurrentWriteOperations;

        return all & ~feature;
    }

    [Fact]
    public void Kind_Memory_IsTheWellKnownValue()
    {
        Assert.Equal(KnowFileSystemKind.Memory, MemoryFileSystem.CreateMemory().Kind);
    }

    [Fact]
    public void Name_CreateMemory_IsNull()
    {
        Assert.Null(MemoryFileSystem.CreateMemory().Name);
    }

    #endregion

    #region Exists as a different resource

    [Fact]
    public void GetFile_PathHoldsDirectory_ExistsAsDifferentResource()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        var file = fileSystem.GetFile("reports");

        Assert.True(file.Exists);
        Assert.True(file.ExistsAsDifferentResource);
    }

    [Fact]
    public void GetDirectory_PathHoldsFile_ExistsAsDifferentResource()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("reports").WriteAllText("summary");

        var directory = fileSystem.GetDirectory("reports");

        Assert.True(directory.Exists);
        Assert.True(directory.ExistsAsDifferentResource);
    }

    [Fact]
    public void GetFile_PathHoldsDirectory_ContentPropertiesAreEmpty()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        var file = fileSystem.GetFile("reports");

        Assert.Equal(0, file.Length);
        Assert.Equal(FileHash.Empty, file.Hash);
        Assert.Null(file.ContentPath);
        Assert.Null(file.CreationTime);
        Assert.Null(file.ModifyTime);
        Assert.False(file.IsHidden);
        Assert.False(file.IsReadOnly);
    }

    [Fact]
    public async Task GetFile_PathHoldsDirectoryRefreshedAsync_ExistsAsDifferentResourceAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        var file = fileSystem.GetFile("reports");
        await file.RefreshInfoAsync();

        Assert.True(file.ExistsAsDifferentResource);
    }

    [Fact]
    public async Task GetDirectory_PathHoldsFileRefreshedAsync_ExistsAsDifferentResourceAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("reports").WriteAllText("summary");

        var directory = fileSystem.GetDirectory("reports");
        await directory.RefreshInfoAsync();

        Assert.True(directory.ExistsAsDifferentResource);
    }

    [Fact]
    public void GetExisting_PathHoldsDirectory_ReturnsTheDirectory()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        var link = fileSystem.GetExisting("reports");

        Assert.IsType<DirectoryLink>(link);
        Assert.False(link.ExistsAsDifferentResource);
    }

    [Fact]
    public void WriteFile_PathHoldsDirectory_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        Assert.Throws<IOException>(() => fileSystem.GetFile("reports").WriteAllText("content"));
    }

    [Fact]
    public void OpenWrite_PathHoldsDirectory_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        Assert.Throws<IOException>(() => fileSystem.GetFile("reports").OpenWrite());
    }

    [Fact]
    public void WriteFile_ExistingFileWithoutOverwrite_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var file = fileSystem.GetFile("report.txt");
        file.WriteAllText("first");

        using var stream = new MemoryStream("second"u8.ToArray());

        Assert.Throws<IOException>(() => file.Write(stream, false));
    }

    #endregion

    #region Failing operations

    [Fact]
    public void ReadFile_OperationFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        operations.Failing = FailingFileSystemOperations.FailingOperation.ReadFile;

        Assert.Throws<IOException>(() => file.ReadAllText());

        operations.Failing = FailingFileSystemOperations.FailingOperation.None;

        Assert.Equal("content", file.ReadAllText());
    }

    [Fact]
    public void WriteFile_OperationFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        operations.Failing = FailingFileSystemOperations.FailingOperation.WriteFile;

        Assert.Throws<IOException>(() => file.WriteAllText("content"));
        Assert.False(file.Exists);
    }

    [Fact]
    public void DeleteFile_OperationFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.DeleteFile;

        Assert.Throws<IOException>(() => file.Delete());
        Assert.True(file.Exists);
    }

    [Fact]
    public void UpdateMetadata_OperationFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.UpdateMetadata;

        Assert.Throws<IOException>(() => file.UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true }));
        Assert.False(file.IsHidden);
    }

    [Fact]
    public void GetHistoryVersions_OperationFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        operations.HistoryFails = true;

        Assert.Throws<IOException>(() => file.GetHistoryVersions());
    }

    [Fact]
    public void ReadFileVersion_OperationFails_MarksTheVersionForRefreshAndRethrows()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.HistoryFails = true;

        Assert.Throws<IOException>(() => version.ReadAllText());
    }

    [Fact]
    public void DeleteFileVersion_OperationFails_MarksTheVersionForRefreshAndRethrows()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.HistoryFails = true;

        Assert.Throws<IOException>(() => version.Delete());
    }

    [Fact]
    public void GetLinks_OperationFails_Rethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var directory = fileSystem.GetDirectory("/reports");
        directory.Create();
        operations.Failing = FailingFileSystemOperations.FailingOperation.GetLinks;

        Assert.Throws<IOException>(() => directory.GetLinks());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_DirectoryThatCannotBeListed_ThrowsTheExceptionOfTheProviderAsync(bool async)
    {
        var directory = new FileSystem(new PrefixFileSystemOperations { DeniesListing = true }).GetDirectory("/reports");
        directory.GetFile("summary.txt").WriteAllText("summary");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => async ? directory.DeleteAsync(true) : Task.Run(() => directory.Delete(true)));

        Assert.Equal("summary", directory.GetFile("summary.txt").ReadAllText());
    }

    #endregion

    #region Failing operations, asynchronously

    [Fact]
    public async Task ReadFileAsync_OperationFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        operations.Failing = FailingFileSystemOperations.FailingOperation.ReadFile;

        await Assert.ThrowsAsync<IOException>(() => file.ReadAllTextAsync());

        operations.Failing = FailingFileSystemOperations.FailingOperation.None;

        Assert.Equal("content", await file.ReadAllTextAsync());
    }

    [Fact]
    public async Task WriteFileAsync_OperationFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        operations.Failing = FailingFileSystemOperations.FailingOperation.WriteFile;

        await Assert.ThrowsAsync<IOException>(() => file.WriteAllTextAsync("content"));
        Assert.False(file.Exists);
    }

    [Fact]
    public async Task WriteFileAsync_ExistingFileWithoutOverwrite_ThrowsIOExceptionAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var file = fileSystem.GetFile("report.txt");
        file.WriteAllText("first");

        using var stream = new MemoryStream("second"u8.ToArray());

        await Assert.ThrowsAsync<IOException>(() => file.WriteAsync(stream, false));
    }

    [Fact]
    public async Task DeleteFileAsync_OperationFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.DeleteFile;

        await Assert.ThrowsAsync<IOException>(() => file.DeleteAsync());
        Assert.True(file.Exists);
    }

    [Fact]
    public async Task CreateDirectoryAsync_OperationFails_RethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var directory = fileSystem.GetDirectory("/reports");
        operations.Failing = FailingFileSystemOperations.FailingOperation.CreateDirectory;

        await Assert.ThrowsAsync<IOException>(() => directory.CreateAsync());
        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task GetLinksAsync_OperationFails_RethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var directory = fileSystem.GetDirectory("/reports");
        directory.Create();
        operations.Failing = FailingFileSystemOperations.FailingOperation.GetLinks;

        await Assert.ThrowsAsync<IOException>(() => directory.GetLinksAsync());
    }

    [Fact]
    public async Task UpdateMetadataAsync_OperationFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.Failing = FailingFileSystemOperations.FailingOperation.UpdateMetadata;

        await Assert.ThrowsAsync<IOException>(() => file.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true }));
        Assert.False(file.IsHidden);
    }

    [Fact]
    public async Task GetHistoryVersionsAsync_OperationFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        operations.HistoryFails = true;

        await Assert.ThrowsAsync<IOException>(() => file.GetHistoryVersionsAsync());
    }

    [Fact]
    public async Task DeleteFileVersionAsync_OperationFails_MarksTheVersionForRefreshAndRethrowsAsync()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.HistoryFails = true;

        await Assert.ThrowsAsync<IOException>(() => version.DeleteAsync());
    }

    [Fact]
    public async Task ReadFileVersionAsync_OperationFails_MarksTheVersionForRefreshAndRethrowsAsync()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        operations.HistoryFails = true;

        await Assert.ThrowsAsync<IOException>(() => version.ReadAllTextAsync());
    }

    [Fact]
    public void DeleteFileVersion_RemovedVersion_DoesNothing()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        version.Delete();

        version.Delete();

        Assert.False(version.Exists);
    }

    [Fact]
    public async Task DeleteFileVersionAsync_RemovedVersion_DoesNothingAsync()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions()[0];
        version.Delete();

        await version.DeleteAsync();

        Assert.False(version.Exists);
    }

    #endregion

    #region Unsupported metadata

    [Theory]
    [InlineData(nameof(FileSystemLinkMetadata.IsReadOnly))]
    [InlineData(nameof(FileSystemLinkMetadata.IsHidden))]
    [InlineData(nameof(FileSystemLinkMetadata.LastWriteTime))]
    public void UpdateMetadata_FieldNotSupported_ThrowsNotSupportedException(string field)
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _, supportsMetadata: false);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        var metadata = field switch
        {
            nameof(FileSystemLinkMetadata.IsReadOnly) => new FileSystemLinkMetadata { IsReadOnly = true },
            nameof(FileSystemLinkMetadata.IsHidden) => new FileSystemLinkMetadata { IsHidden = true },
            _ => new FileSystemLinkMetadata { LastWriteTime = new DateTime(2026, 1, 1) }
        };

        Assert.Throws<NotSupportedException>(() => file.UpdateMetadata(metadata));
    }

    [Theory]
    [InlineData(nameof(FileSystemLinkMetadata.IsReadOnly))]
    [InlineData(nameof(FileSystemLinkMetadata.IsHidden))]
    [InlineData(nameof(FileSystemLinkMetadata.LastWriteTime))]
    public async Task UpdateMetadataAsync_FieldNotSupported_ThrowsNotSupportedExceptionAsync(string field)
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _, supportsMetadata: false);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        var metadata = field switch
        {
            nameof(FileSystemLinkMetadata.IsReadOnly) => new FileSystemLinkMetadata { IsReadOnly = true },
            nameof(FileSystemLinkMetadata.IsHidden) => new FileSystemLinkMetadata { IsHidden = true },
            _ => new FileSystemLinkMetadata { LastWriteTime = new DateTime(2026, 1, 1) }
        };

        await Assert.ThrowsAsync<NotSupportedException>(() => file.UpdateMetadataAsync(metadata));
    }

    #endregion

    #region Access rights

    [Fact]
    public void CanWrite_PathHoldsDirectory_IsFalse()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        Assert.False(fileSystem.GetFile("reports").CanWrite);
    }

    [Fact]
    public void DemandWriteAccess_DirectoryPathHoldsFile_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("reports").WriteAllText("summary");

        var exception = Assert.Throws<IOException>(() => fileSystem.GetDirectory("reports").DemandWriteAccess());

        Assert.Contains("File with the same name already exists", exception.Message);
    }

    [Fact]
    public void DemandWriteAccess_FilePathHoldsDirectory_ThrowsIOException()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("reports").Create();

        var exception = Assert.Throws<IOException>(() => fileSystem.GetFile("reports").DemandWriteAccess());

        Assert.Contains("Directory with the same name already exists", exception.Message);
    }

    [Fact]
    public void RemovedFileVersion_HasNoReadAccess()
    {
        var version = CreateRemovedVersion();

        Assert.False(version.CanRead);
        Assert.Throws<FileNotFoundException>(() => version.ReadAllText());
    }

    [Fact]
    public void WriteFile_ReadOnlyFileSystem_ThrowsNotSupportedException()
    {
        var fileSystem = ReadOnlyFileSystemOperations.CreateFileSystem(out var writable);
        writable.GetFile("/report.txt").WriteAllText("content");

        Assert.Equal("content", fileSystem.GetFile("/report.txt").ReadAllText());
        Assert.Throws<NotSupportedException>(() => fileSystem.GetFile("/report.txt").WriteAllText("changed"));
    }

    private static FileVersionLink CreateRemovedVersion()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var version = file.GetHistoryVersions()[0];
        version.Delete();
        version.RefreshInfo();

        return version;
    }

    #endregion

    #region Streams without direct access

    [Fact]
    public void OpenWrite_NoDirectAccess_WritesThroughTheWriteOperation()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");

        using (var stream = file.OpenWrite())
            stream.Write("content"u8);

        Assert.Equal("content", file.ReadAllText());
    }

    [Fact]
    public void OpenReadWrite_MissingFileNoDirectAccess_WritesThroughTheWriteOperation()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");

        using (var stream = file.OpenReadWrite())
            stream.Write("content"u8);

        Assert.Equal("content", file.ReadAllText());
    }

    [Fact]
    public void OpenRead_NoDirectAccess_ReadsThroughATemporaryFile()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");

        using var stream = file.OpenRead();
        using var reader = new StreamReader(stream);

        Assert.False(stream.CanWrite);
        Assert.Equal("content", reader.ReadToEnd());
    }

    [Fact]
    public void OpenReadWrite_ExistingFileNoDirectAccess_WritesBackOnClose()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");

        using (var stream = file.OpenReadWrite())
        {
            stream.SetLength(0);
            stream.Write("second"u8);
        }

        Assert.Equal("second", file.ReadAllText());
    }

    [Fact]
    public void OpenRead_DirectAccessFails_MarksTheLinkForRefreshAndRethrows()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.SupportsDirectAccess = true;
        operations.Failing = FailingFileSystemOperations.FailingOperation.OpenFileStream;

        Assert.Throws<IOException>(() => file.OpenRead());
    }

    [Fact]
    public async Task OpenReadAsync_DirectAccessFails_MarksTheLinkForRefreshAndRethrowsAsync()
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.SupportsDirectAccess = true;
        operations.Failing = FailingFileSystemOperations.FailingOperation.OpenFileStream;

        await Assert.ThrowsAsync<IOException>(() => file.OpenReadAsync());
    }

    [Fact]
    public async Task OpenAsync_ExistingFileWithoutOverwrite_ThrowsIOExceptionAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var file = fileSystem.GetFile("report.txt");
        file.WriteAllText("content");

        await Assert.ThrowsAsync<IOException>(() => file.OpenAsync(FileAccess.Write));
    }

    #endregion

    #region Watchers

    [Fact]
    public void CreateWatcher_FileSystemWithWatchOperations_DelegatesToTheProvider()
    {
        var fileSystem = WatchFailingFileSystemOperations.CreateFileSystem(out var operations);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("content");
        operations.WatchDenied.Add(file.FullName);

        Assert.Throws<IOException>(() => file.CreateWatcher());

        operations.WatchDenied.Clear();

        using var watcher = file.CreateWatcher();

        Assert.Same(file, watcher.Link);
    }

    #endregion

    #region Names the Windows host rejects

    [Theory]
    [InlineData("report:2026.txt")]
    [InlineData("a*b?c<d>|\".txt")]
    public void GetFile_NameTheHostRejects_IsAddressableAndRoundTrips(string name)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var directory = fileSystem.GetDirectory("/reports");
        directory.Create();

        var file = fileSystem.GetFile("/reports/" + name);
        file.WriteAllText("content");

        Assert.Equal(name, file.Name);
        Assert.Equal("/reports", file.ParentFullName);

        var listed = Assert.Single(directory.GetFiles());
        Assert.Equal(file.FullName, listed.FullName);
        Assert.Equal("content", fileSystem.GetFile(listed.FullName).ReadAllText());
    }

    [Theory]
    [InlineData("C:")]
    [InlineData("2026-08-03T14:00:00Z")]
    public void GetDirectory_ColonInName_IsAddressable(string name)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var directory = fileSystem.GetDirectory("/" + name);
        directory.Create();

        directory.GetFile("report.csv").WriteAllText("content");

        Assert.Equal(name, directory.Name);
        Assert.Equal("/", directory.ParentFullName);
        Assert.Equal("content", fileSystem.GetFile($"/{name}/report.csv").ReadAllText());
        Assert.Equal([$"/{name}", $"/{name}/report.csv"], fileSystem.Root!.GetLinks(recursive: true).Select(x => x.FullName).Order());
    }

    #endregion

    #region Relative segments

    [Theory]
    [InlineData("/docs/../notes.txt", "/notes.txt")]
    [InlineData("docs\\..\\notes.txt", "/notes.txt")]
    [InlineData("/../../notes.txt", "/notes.txt")]
    [InlineData("/docs/./2026/../notes.txt", "/docs/notes.txt")]
    [InlineData("/docs/2026/./../notes.txt", "/docs/notes.txt")]
    [InlineData("./notes.txt", "/notes.txt")]
    [InlineData("/docs/./notes.txt", "/docs/notes.txt")]
    [InlineData("docs\\.\\notes.txt", "/docs/notes.txt")]
    [InlineData("/docs/..notes/a..b.txt", "/docs/..notes/a..b.txt")]
    [InlineData("/docs/.../notes.txt", "/docs/.../notes.txt")]
    [InlineData("/.docs/.notes", "/.docs/.notes")]
    [InlineData("/docs./notes.", "/docs./notes.")]
    public void GetFile_RelativeSegment_IsResolvedBelowTheRoot(string fullName, string expected)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();

        Assert.Equal(expected, fileSystem.GetFile(fullName).FullName);
        Assert.Equal(expected, fileSystem.GetDirectory(fullName).FullName);
        Assert.Equal(expected, fileSystem.GetDirectory("/").GetFile(fullName).FullName);
    }

    [Theory]
    [InlineData("..", "/")]
    [InlineData("/docs/../..", "/")]
    [InlineData("/docs/2026/..", "/docs")]
    [InlineData(".", "/")]
    [InlineData("/docs/.", "/docs")]
    public void GetDirectory_TrailingRelativeSegment_IsResolvedBelowTheRoot(string fullName, string expected)
    {
        Assert.Equal(expected, MemoryFileSystem.CreateMemory().GetDirectory(fullName).FullName);
    }

    [Theory]
    [InlineData("..")]
    [InlineData("/docs/..")]
    [InlineData(".")]
    [InlineData("/docs/.")]
    public async Task GetFile_RelativeSegmentAsFileName_ThrowsArgumentExceptionAsync(string fullName)
    {
        foreach (var fileSystem in new[] { MemoryFileSystem.CreateMemory(), new FileSystem(new FakeSyncOperations()) })
        {
            Assert.Throws<ArgumentException>(() => fileSystem.GetFile(fullName));
            await Assert.ThrowsAsync<ArgumentException>(() => fileSystem.GetFileAsync(fullName));
        }
    }

    [Fact]
    public void GetFile_ParentSegmentWithoutRootedPaths_IsKept()
    {
        var fileSystem = new FileSystem(new FakeSyncOperations());

        Assert.Equal("docs/../notes.txt", fileSystem.GetFile("docs/../notes.txt").FullName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RootedPaths_ProviderReportsNamesWithoutLeadingSeparator_LinksAreRootedAsync(bool async)
    {
        var fileSystem = new FileSystem(new RelativeNameOperations(MemoryFileSystem.CreateMemory()));
        fileSystem.GetDirectory("reports/2026").Create();
        var root = fileSystem.GetDirectory("/");

        var links = async ? await root.GetLinksAsync("*", true) : root.GetLinks("*", true);
        var existing = async ? await fileSystem.GetExistingAsync("reports/2026") : fileSystem.GetExisting("reports/2026");

        Assert.Equal(["/reports", "/reports/2026"], links.Select(x => x.FullName).Order());
        Assert.Equal("/reports/2026", existing!.FullName);
        Assert.Equal("/reports", existing.Parent!.FullName);
    }

    #endregion

    #region Relative names

    [Theory]
    [InlineData("/reports/2026/summary", "/", "reports/2026/summary")]
    [InlineData("/reports/2026/summary", "/reports", "2026/summary")]
    [InlineData("/reports", "/reports", "")]
    [InlineData("/", "/", "")]
    [InlineData("/reports/2026/summary", "/archive", null)]
    [InlineData("/reports-2026", "/reports", null)]
    [InlineData("/reports", "/reports/2026", null)]
    [InlineData("/reports/./../notes.txt", "/reports", null)]
    public void GetRelativeNameTo_VariousLinks_CorrectResult(string fullName, string parentFullName, string? expected)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();

        Assert.Equal(expected, fileSystem.GetDirectory(fullName).GetRelativeNameTo(fileSystem.GetDirectory(parentFullName)));
    }

    #endregion

    #region Listing validation

    [Fact]
    public void GetLinksCore_UnknownLinkKind_ThrowsInvalidOperationException()
    {
        var directory = CreateListedDirectory();
        var info = new FakeLinkInfo("/reports/summary.txt", null);

        var exception = Assert.Throws<InvalidOperationException>(() => directory.FileSystem.GetLinksCore([info], directory, false));

        Assert.Contains(nameof(IFileSystemStructureLinkInfo.IsDirectory), exception.Message);
    }

    [Fact]
    public void GetLinksCore_FileWithoutFileInfo_ThrowsInvalidOperationException()
    {
        var directory = CreateListedDirectory();
        var info = new FakeLinkInfo("/reports/summary.txt", false);

        var exception = Assert.Throws<InvalidOperationException>(() => directory.FileSystem.GetLinksCore([info], directory, false));

        Assert.Contains(nameof(IFileLinkInfo), exception.Message);
    }

    [Fact]
    public void GetLinksCore_LinkOutsideTheDirectory_ThrowsInvalidOperationException()
    {
        var directory = CreateListedDirectory();
        var info = new FakeLinkInfo("/archive/summary", true);

        var exception = Assert.Throws<InvalidOperationException>(() => directory.FileSystem.GetLinksCore([info], directory, false));

        Assert.Contains("is not child of", exception.Message);
    }

    [Fact]
    public void GetLinksCore_NestedLinkWithoutRecursion_ThrowsInvalidOperationException()
    {
        var directory = CreateListedDirectory();
        var info = new FakeLinkInfo("/reports/2026/summary", true);

        var exception = Assert.Throws<InvalidOperationException>(() => directory.FileSystem.GetLinksCore([info], directory, false));

        Assert.Contains("is not direct child of", exception.Message);
    }

    [Fact]
    public void GetLinksCore_NestedLinkWithRecursion_IsAccepted()
    {
        var directory = CreateListedDirectory();
        var info = new FakeLinkInfo("/reports/2026/summary", true);

        var links = directory.FileSystem.GetLinksCore([info], directory, true);

        Assert.Equal("/reports/2026/summary", Assert.Single(links).FullName);
    }

    [Theory]
    [InlineData("/reports/../up", false)]
    [InlineData("/reports/..", false)]
    [InlineData("/reports/2026/../../up", true)]
    [InlineData("/reports/.", false)]
    [InlineData("/reports/2026/./up", true)]
    public void GetLinksCore_RelativeSegment_IsSkipped(string fullName, bool recursive)
    {
        var directory = CreateListedDirectory();

        var links = directory.FileSystem.GetLinksCore([new FakeLinkInfo(fullName, true), new FakeLinkInfo("/reports/2026", true)], directory, recursive);

        Assert.Equal("/reports/2026", Assert.Single(links).FullName);
    }

    private static DirectoryLink CreateListedDirectory()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var directory = fileSystem.GetDirectory("/reports");
        directory.Create();

        return directory;
    }

    #endregion

    #region Link info

    [Fact]
    public void MissingFile_ReportsEmptyInfo()
    {
        var file = MemoryFileSystem.CreateMemory().GetFile("missing.txt");

        Assert.False(file.Exists);
        Assert.False(file.ExistsAsDifferentResource);
        Assert.Null(file.CreationTime);
        Assert.Null(file.ModifyTime);
        Assert.False(file.IsHidden);
        Assert.False(file.IsReadOnly);
        Assert.Equal(0, file.Length);
        Assert.Equal(FileHash.Empty, file.Hash);
        Assert.Null(file.ContentPath);
    }

    [Fact]
    public void MissingDirectory_ReportsEmptyInfo()
    {
        var directory = MemoryFileSystem.CreateMemory().GetDirectory("missing");

        Assert.False(directory.Exists);
        Assert.Null(directory.CreationTime);
        Assert.Null(directory.ModifyTime);
        Assert.False(directory.IsHidden);
        Assert.False(directory.IsReadOnly);
    }

    [Fact]
    public void RemovedFileVersion_ReportsEmptyInfo()
    {
        var fileSystem = VersioningFileSystemOperations.CreateFileSystem(out _);
        var file = fileSystem.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var version = file.GetHistoryVersions()[0];
        var modifyTime = version.ModifyTime;
        version.Delete();
        version.RefreshInfo();

        Assert.False(version.Exists);
        Assert.Equal(modifyTime, version.ModifyTime);
        Assert.Equal(modifyTime, version.CreationTime);
        Assert.Equal(0, version.Length);
        Assert.Equal(FileHash.Empty, version.Hash);
        Assert.Null(version.ContentPath);
    }

    [Fact]
    public void ExistsAsDifferentFileSystemLinkInfo_KeepsTheRequestedPathAndKind()
    {
        var info = new FileSystem.ExistsAsDifferentFileSystemLinkInfo("/reports", true);

        Assert.Equal("/reports", info.FullName);
        Assert.True(info.IsDirectory);
    }

    #endregion

    #region TransferOptions defaults

    [Fact]
    public void TransferOptions_WithoutResolvers_ReportsError()
    {
        var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy);
        var fileSystem = MemoryFileSystem.CreateMemory();
        var source = fileSystem.GetFile("source.txt");
        var destination = fileSystem.GetFile("destination.txt");

        Assert.Equal(FileSystemConflictResolveMode.Error, options.ConflictResolver(source, destination));
        Assert.Equal(FileSystemExceptionResolveMode.Error, options.ExceptionResolver(source, destination, new IOException(), 1));
    }

    [Fact]
    public void TransferOptions_ContentComparerWithDifferentLengths_ReportsNotEqual()
    {
        var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy);
        var fileSystem = MemoryFileSystem.CreateMemory();
        var first = fileSystem.GetFile("first.txt");
        first.WriteAllText("short");
        var second = fileSystem.GetFile("second.txt");
        second.WriteAllText("much longer content");

        Assert.False(options.FileContentComparer(first, second));
    }

    [Fact]
    public void TransferOptions_ContentComparerWithoutHashes_ReportsUnknown()
    {
        var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy);
        var fileSystem = MemoryFileSystem.CreateMemory();
        var first = fileSystem.GetFile("first.txt");
        var second = fileSystem.GetFile("second.txt");

        Assert.Equal(FileHash.Empty, first.Hash);
        Assert.Null(options.FileContentComparer(first, second));
    }

    #endregion

    #region HasEqualContent

    [Fact]
    public void HasEqualContent_DifferentLength_ReturnsFalse()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var first = fileSystem.GetFile("first.txt");
        first.WriteAllText("short");
        var second = fileSystem.GetFile("second.txt");
        second.WriteAllText("much longer content");

        Assert.False(first.HasEqualContent(second));
    }

    [Fact]
    public async Task HasEqualContentAsync_DifferentLength_ReturnsFalseAsync()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var first = fileSystem.GetFile("first.txt");
        first.WriteAllText("short");
        var second = fileSystem.GetFile("second.txt");
        second.WriteAllText("much longer content");

        Assert.False(await first.HasEqualContentAsync(second));
    }

    #endregion

    #region CompareStreams

    [Theory]
    [InlineData("shorter", "much longer content")]
    [InlineData("much longer content", "shorter")]
    public void CompareStreams_DifferentLengths_ReturnsFalse(string first, string second)
    {
        using var a = new MemoryStream(Encoding.UTF8.GetBytes(first));
        using var b = new MemoryStream(Encoding.UTF8.GetBytes(second));

        Assert.False(FileSystem.CompareStreams(a, b));
    }

    [Fact]
    public void CompareStreams_NonSeekableEqualContent_ReturnsTrue()
    {
        using var a = new NonSeekableStream("content"u8.ToArray());
        using var b = new NonSeekableStream("content"u8.ToArray());

        Assert.True(FileSystem.CompareStreams(a, b));
    }

    [Fact]
    public void CompareStreams_NonSeekableDifferentContent_ReturnsFalse()
    {
        using var a = new NonSeekableStream("content"u8.ToArray());
        using var b = new NonSeekableStream("summary"u8.ToArray());

        Assert.False(FileSystem.CompareStreams(a, b));
    }

    #endregion
    private sealed class RelativeNameOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
    {
        public override IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => base.GetLinkInfo(fullName) is { } info ? ToRelative(info) : null;
        public override Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult(GetLinkInfo(fullName));
        public override IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => base.GetLinks(directory, options).Select(ToRelative).ToList();
        public override Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.FromResult(GetLinks(directory, options));
        public override IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => ToRelative(base.CreateDirectory(directory));

        private static IFileSystemStructureLinkInfo ToRelative(IFileSystemStructureLinkInfo info) => new FakeLinkInfo(info.FullName.Length > 1 ? info.FullName.TrimStart('/') : info.FullName, info.IsDirectory);
    }
}
