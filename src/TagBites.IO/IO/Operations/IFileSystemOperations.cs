using System.IO;

namespace TagBites.IO.Operations
{
    public interface IFileSystemOperations : IFileSystemReadOperations
    {
        IFileLinkInfo WriteFile(FileLink file, Stream stream);
        IFileLinkInfo MoveFile(FileLink source, FileLink destination);
        void DeleteFile(FileLink file);

        IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory);
        IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination);
        void DeleteDirectory(DirectoryLink directory, bool recursive);

        IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata);
    }
}
