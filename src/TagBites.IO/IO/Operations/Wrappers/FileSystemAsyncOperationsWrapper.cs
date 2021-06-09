using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class FileSystemAsyncOperationsWrapper : IFileSystemAsyncOperations
    {
        private IFileSystemOperations Proxy { get; }

        public FileSystemAsyncOperationsWrapper(IFileSystemOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public string CorrectPath(string path) => Proxy.CorrectPath(path);
        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);

        public Task<Stream> ReadFileAsync(FileLink file) => Task.Run(() => Proxy.ReadFile(file));
        public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream) => Task.Run(() => Proxy.WriteFile(file, stream));
        public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination) => Task.Run(() => Proxy.MoveFile(source, destination));
        public Task DeleteFileAsync(FileLink file) => Task.Run(() => Proxy.DeleteFile(file));

        public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory) => Task.Run(() => Proxy.CreateDirectory(directory));
        public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination) => Task.Run(() => Proxy.MoveDirectory(source, destination));
        public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive) => Task.Run(() => Proxy.DeleteDirectory(directory, recursive));
        public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options) => Task.Run(() => Proxy.GetLinks(directory, options));

        public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => Task.Run(() => Proxy.UpdateMetadata(link, metadata));
    }
}
