using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class ReadOnlyFileSystemOperations : IFileSystemReadOperations
{
    private readonly FileSystem _inner = MemoryFileSystem.CreateMemory();

    public string Kind => _inner.Kind;
    public string? Name => _inner.Name;

    private IFileSystemWriteOperations Operations => _inner.WriteOperations!;


    public IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Operations.GetLinkInfo(fullName);
    public void ReadFile(FileLink file, Stream stream) => Operations.ReadFile(file, stream);
    public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Operations.GetLinks(directory, options);

    public static FileSystem CreateFileSystem(out FileSystem writable)
    {
        var operations = new ReadOnlyFileSystemOperations();
        writable = operations._inner;
        return new FileSystem(operations);
    }
}
