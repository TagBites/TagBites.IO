using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class AsyncToSynchWriteOperationsWrapper : AsyncToSynchReadOperationsWrapper, IFileSystemWriteOperations
    {
        private IFileSystemAsyncWriteOperations Proxy { get; }

        public AsyncToSynchWriteOperationsWrapper(IFileSystemAsyncWriteOperations operations)
            : base(operations)
        {
            Proxy = operations;
        }


        public IFileLinkInfo CreateNewFile(FileLink file, Stream stream) => Task.Run(() => Proxy.CreateNewFileAsync(file, stream)).GetAwaiter().GetResult();
        public IFileLinkInfo WriteFile(FileLink file, Stream stream) => Task.Run(() => Proxy.WriteFileAsync(file, stream)).GetAwaiter().GetResult();
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination) => Task.Run(() => Proxy.MoveFileAsync(source, destination)).GetAwaiter().GetResult();
        public void DeleteFile(FileLink file) => Task.Run(() => Proxy.DeleteFileAsync(file)).GetAwaiter().GetResult();

        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => Task.Run(() => Proxy.CreateDirectoryAsync(directory)).GetAwaiter().GetResult();
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => Task.Run(() => Proxy.MoveDirectoryAsync(source, destination)).GetAwaiter().GetResult();
        public void DeleteDirectory(DirectoryLink directory, bool recursive) => Task.Run(() => Proxy.DeleteDirectoryAsync(directory, recursive)).GetAwaiter().GetResult();
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.Run(() => Proxy.UpdateMetadataAsync(link, metadata)).GetAwaiter().GetResult();
    }
}
