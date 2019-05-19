namespace TagBites.IO.Operations
{
    public interface IFileSystemPermissionsOperations
    {
        bool HasReadAccess(FileSystemStructureLink link);
        bool HasWriteAccess(FileSystemStructureLink link);
    }
}
