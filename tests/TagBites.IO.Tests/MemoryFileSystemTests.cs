using TagBites.IO.Operations;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", KnowFileSystemKind.Memory)]
public class MemoryFileSystemTests
{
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
    public void Kind_Memory_IsTheWellKnownValue()
    {
        Assert.Equal(KnowFileSystemKind.Memory, MemoryFileSystem.CreateMemory().Kind);
    }

    [Fact]
    public void Name_CreateMemory_IsNull()
    {
        Assert.Null(MemoryFileSystem.CreateMemory().Name);
    }

    [Fact]
    public void ReadFile_MissingFile_ThrowsFileNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();
        using var stream = new MemoryStream();

        Assert.Throws<FileNotFoundException>(() => operations.ReadFile(fileSystem.GetFile("/missing.txt"), stream));
    }

    [Fact]
    public void WriteFile_PathHoldsDirectory_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetDirectory("/reports").Create();
        using var stream = new MemoryStream("content"u8.ToArray());

        Assert.Throws<IOException>(() => operations.WriteFile(fileSystem.GetFile("/reports"), stream, true));
    }

    [Fact]
    public void WriteFile_ExistingFileWithoutOverwrite_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetFile("/report.txt").WriteAllText("first");
        using var stream = new MemoryStream("second"u8.ToArray());

        Assert.Throws<IOException>(() => operations.WriteFile(fileSystem.GetFile("/report.txt"), stream, false));
    }

    [Fact]
    public void MoveFile_MissingSource_ThrowsFileNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();

        Assert.Throws<FileNotFoundException>(() => operations.MoveFile(fileSystem.GetFile("/missing.txt"), fileSystem.GetFile("/final.txt"), true));
    }

    [Fact]
    public void MoveFile_ExistingDestinationWithoutOverwrite_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetFile("/draft.txt").WriteAllText("draft");
        fileSystem.GetFile("/final.txt").WriteAllText("final");

        Assert.Throws<IOException>(() => operations.MoveFile(fileSystem.GetFile("/draft.txt"), fileSystem.GetFile("/final.txt"), false));
    }

    [Fact]
    public void CreateDirectory_PathHoldsFile_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetFile("/reports").WriteAllText("occupied");

        Assert.Throws<IOException>(() => operations.CreateDirectory(fileSystem.GetDirectory("/reports")));
    }

    [Fact]
    public void MoveDirectory_MissingSource_ThrowsDirectoryNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();

        Assert.Throws<DirectoryNotFoundException>(() => operations.MoveDirectory(fileSystem.GetDirectory("/missing"), fileSystem.GetDirectory("/final")));
    }

    [Fact]
    public void MoveDirectory_ExistingDestination_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetDirectory("/drafts").Create();
        fileSystem.GetDirectory("/final").Create();

        Assert.Throws<IOException>(() => operations.MoveDirectory(fileSystem.GetDirectory("/drafts"), fileSystem.GetDirectory("/final")));
    }

    [Fact]
    public void DeleteDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();

        Assert.Throws<DirectoryNotFoundException>(() => operations.DeleteDirectory(fileSystem.GetDirectory("/missing"), true));
    }

    [Fact]
    public void WriteFile_MissingParentDirectory_ThrowsDirectoryNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();
        using var stream = new MemoryStream("content"u8.ToArray());

        Assert.Throws<DirectoryNotFoundException>(() => operations.WriteFile(fileSystem.GetFile("/missing/report.txt"), stream, true));
    }

    [Fact]
    public void OpenFileStream_MissingFileForRead_ThrowsFileNotFoundException()
    {
        var (fileSystem, operations) = CreateOperations();
        var direct = (IFileSystemDirectReadWriteOperations)operations;

        Assert.Throws<FileNotFoundException>(() => direct.OpenFileStream(fileSystem.GetFile("/missing.txt"), FileAccess.Read, false));
    }

    [Fact]
    public void OpenFileStream_ExistingFileForWriteWithoutOverwrite_ThrowsIOException()
    {
        var (fileSystem, operations) = CreateOperations();
        fileSystem.GetFile("/report.txt").WriteAllText("content");
        var direct = (IFileSystemDirectReadWriteOperations)operations;

        Assert.Throws<IOException>(() => direct.OpenFileStream(fileSystem.GetFile("/report.txt"), FileAccess.Write, false));
    }

    [Fact]
    public void OpenFileStream_UnknownAccess_ThrowsArgumentOutOfRangeException()
    {
        var (fileSystem, operations) = CreateOperations();
        var direct = (IFileSystemDirectReadWriteOperations)operations;

        Assert.Throws<ArgumentOutOfRangeException>(() => direct.OpenFileStream(fileSystem.GetFile("/report.txt"), (FileAccess)99, true));
    }

    [Fact]
    public void Hash_PathHoldsDirectory_IsEmpty()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetDirectory("/reports").Create();

        Assert.Equal(FileHash.Empty, fileSystem.GetFile("/reports").Hash);
    }

    private static (FileSystem FileSystem, IFileSystemWriteOperations Operations) CreateOperations()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        return (fileSystem, fileSystem.WriteOperations!);
    }
}
