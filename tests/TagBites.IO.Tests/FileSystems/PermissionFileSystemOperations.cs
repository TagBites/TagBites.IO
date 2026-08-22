using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class PermissionFileSystemOperations : ProxyFileSystemOperations
{
    public HashSet<string> ReadDenied { get; } = new(StringComparer.Ordinal);
    public HashSet<string> WriteDenied { get; } = new(StringComparer.Ordinal);

    private PermissionFileSystemOperations(FileSystem system)
        : base(system)
    { }


    public override bool HasReadAccess(FileSystemStructureLink link) => !ReadDenied.Contains(link.FullName);
    public override bool HasWriteAccess(FileSystemStructureLink link) => !WriteDenied.Contains(link.FullName);

    public static FileSystem CreateFileSystem(out PermissionFileSystemOperations operations)
    {
        operations = new PermissionFileSystemOperations(MemoryFileSystem.CreateMemory());
        return new FileSystem(operations);
    }
}
