using TagBites.IO.Operations;
using TagBites.IO.Streams;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class FailingFileSystemOperations : IFileSystemWriteOperations, IFileSystemFeatureSupport, IFileSystemDirectReadWriteOperations
{
    private readonly FileSystem _inner = MemoryFileSystem.CreateMemory();
    private int _readCount;

    public string Kind => _inner.Kind;
    public string? Name => _inner.Name;

    public FileSystemOperationsFeatures Features { get; }

    public FailingOperation Failing { get; set; }
    public bool SupportsDirectAccess { get; set; }

    private IFileSystemWriteOperations Operations => _inner.WriteOperations!;

    private FailingFileSystemOperations(bool supportsMetadata, bool supportsConcurrentWrite)
    {
        Features = FileSystemOperationsFeatures.HierarchicalDirectories;

        if (supportsConcurrentWrite)
            Features |= FileSystemOperationsFeatures.ConcurrentWriteOperations;
        if (supportsMetadata)
        {
            Features |= FileSystemOperationsFeatures.HiddenAttribute
                        | FileSystemOperationsFeatures.ReadOnlyAttribute
                        | FileSystemOperationsFeatures.LastWriteTimeAttributes;
        }
    }


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Operations.GetLinkInfo(fullName);
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
    {
        ThrowIfFailing(FailingOperation.GetLinks);
        return Operations.GetLinks(directory, options);
    }

    public void ReadFile(FileLink file, Stream stream)
    {
        ThrowIfFailing(FailingOperation.ReadFile);
        Operations.ReadFile(file, stream);
    }
    public IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        ThrowIfFailing(FailingOperation.WriteFile);
        ThrowIfRead();
        return Operations.WriteFile(file, stream, overwrite);
    }
    public IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
    {
        ThrowIfFailing(FailingOperation.MoveFile);
        return Operations.MoveFile(source, destination, overwrite);
    }
    public void DeleteFile(FileLink file)
    {
        ThrowIfFailing(FailingOperation.DeleteFile);
        Operations.DeleteFile(file);
    }

    public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        ThrowIfFailing(FailingOperation.CreateDirectory);
        return Operations.CreateDirectory(directory);
    }
    public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
    {
        ThrowIfFailing(FailingOperation.MoveDirectory);
        return Operations.MoveDirectory(source, destination);
    }
    public void DeleteDirectory(DirectoryLink directory, bool recursive)
    {
        ThrowIfFailing(FailingOperation.DeleteDirectory);
        Operations.DeleteDirectory(directory, recursive);
    }

    public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
    {
        ThrowIfFailing(FailingOperation.UpdateMetadata);
        return Operations.UpdateMetadata(link, metadata);
    }

    public FileAccess GetSupportedDirectAccess(FileLink file) => SupportsDirectAccess ? FileAccess.ReadWrite : 0;
    public Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        ThrowIfFailing(FailingOperation.OpenFileStream);

        if (access != FileAccess.Read)
        {
            ThrowIfRead();
            return _inner.DirectReadWriteOperations!.OpenFileStream(file, access, overwrite);
        }

        var stream = _inner.DirectReadWriteOperations!.OpenFileStream(file, access, overwrite);
        _readCount++;
        return new NotifyOnCloseStream(stream, () => _readCount--);
    }

    private void ThrowIfFailing(FailingOperation operation)
    {
        if (Failing == operation)
            throw new IOException($"{operation} is not available.");
    }
    private void ThrowIfRead()
    {
        if (_readCount > 0 && (Features & FileSystemOperationsFeatures.ConcurrentWriteOperations) == 0)
            throw new IOException("The storage allows a single open stream.");
    }

    public static FileSystem CreateFileSystem(out FailingFileSystemOperations operations, bool supportsMetadata = true, bool supportsConcurrentWrite = true)
    {
        operations = new FailingFileSystemOperations(supportsMetadata, supportsConcurrentWrite);
        return new FileSystem(operations);
    }

    public enum FailingOperation
    {
        None,
        GetLinks,
        ReadFile,
        WriteFile,
        MoveFile,
        DeleteFile,
        CreateDirectory,
        MoveDirectory,
        DeleteDirectory,
        UpdateMetadata,
        OpenFileStream
    }
}
