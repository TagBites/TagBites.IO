using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class SynchToAsyncWriteOperationsWrapper : SynchToAsyncReadOperationsWrapper, IFileSystemAsyncWriteOperations
    {
        private IFileSystemWriteOperations Proxy { get; }

        public SynchToAsyncWriteOperationsWrapper(IFileSystemWriteOperations operations)
            : base(operations)
        {
            Proxy = operations;
        }


        public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite) => Task.Run(() => Proxy.WriteFile(file, stream, overwrite));
        public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite) => Task.Run(() => Proxy.MoveFile(source, destination, overwrite));
        public Task DeleteFileAsync(FileLink file) => Task.Run(() => Proxy.DeleteFile(file));

        public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.Run(() => Proxy.CreateDirectory(directory));
        public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.Run(() => Proxy.MoveDirectory(source, destination));
        public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive) => Task.Run(() => Proxy.DeleteDirectory(directory, recursive));

        public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.Run(() => Proxy.UpdateMetadata(link, metadata));
    }
}
