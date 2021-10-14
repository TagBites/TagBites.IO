using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO.Operations
{
    internal class FileSystemAsyncReadOperationsWrapper : IFileSystemOperations
    {
        private IFileSystemAsyncReadOperations Proxy { get; }

        public FileSystemAsyncReadOperationsWrapper(IFileSystemAsyncReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);

        public Stream ReadFile(FileLink file)
        {
            return Task.Run(() => Proxy.ReadFileAsync(file)).GetAwaiter().GetResult();
        }
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            return Task.Run(() => Proxy.GetLinksAsync(directory, options)).GetAwaiter().GetResult();
        }
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public IFileLinkInfo WriteFile(FileLink file, Stream stream)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return Task.Run(() => operations.WriteFileAsync(file, stream)).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return Task.Run(() => operations.MoveFileAsync(source, destination)).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public void DeleteFile(FileLink file)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                Task.Run(() => operations.DeleteFileAsync(file)).GetAwaiter().GetResult();
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return Task.Run(() => operations.CreateDirectoryAsync(directory)).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return Task.Run(() => operations.MoveDirectoryAsync(source, destination)).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public void DeleteDirectory(DirectoryLink directory, bool recursive)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                Task.Run(() => operations.DeleteDirectoryAsync(directory, recursive)).GetAwaiter().GetResult();
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return Task.Run(() => operations.UpdateMetadataAsync(link, metadata)).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
    }
}
