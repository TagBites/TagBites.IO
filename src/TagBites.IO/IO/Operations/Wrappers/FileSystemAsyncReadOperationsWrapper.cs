using System;
using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    internal class FileSystemAsyncReadOperationsWrapper : IFileSystemOperations, IFileSystemPermissionsOperations, IDisposable
    {
        private IFileSystemAsyncReadOperations Proxy { get; }

        public FileSystemAsyncReadOperationsWrapper(IFileSystemAsyncReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);

        public Stream ReadFile(FileLink file) => Proxy.ReadFileAsync(file).ConfigureAwait(false).GetAwaiter().GetResult();
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            return Proxy.GetLinksAsync(directory, options).ConfigureAwait(false).GetAwaiter().GetResult();
        }
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public IFileLinkInfo WriteFile(FileLink file, Stream stream)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return operations.WriteFileAsync(file, stream).ConfigureAwait(false).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return operations.MoveFileAsync(source, destination).ConfigureAwait(false).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public void DeleteFile(FileLink file)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                operations.DeleteFileAsync(file).ConfigureAwait(false).GetAwaiter().GetResult();
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return operations.CreateDirectoryAsync(directory).ConfigureAwait(false).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return operations.MoveDirectoryAsync(source, destination).ConfigureAwait(false).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }
        public void DeleteDirectory(DirectoryLink directory, bool recursive)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                operations.DeleteDirectoryAsync(directory, recursive).ConfigureAwait(false).GetAwaiter().GetResult();
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
        {
            if (Proxy is IFileSystemAsyncOperations operations)
                return operations.UpdateMetadataAsync(link, metadata).ConfigureAwait(false).GetAwaiter().GetResult();

            throw new NotSupportedException();
        }

        public bool HasReadAccess(FileSystemStructureLink link) => (Proxy as IFileSystemPermissionsOperations)?.HasReadAccess(link) ?? true;
        public bool HasWriteAccess(FileSystemStructureLink link) => (Proxy as IFileSystemPermissionsOperations)?.HasWriteAccess(link) ?? true;

        public void Dispose() => (Proxy as IDisposable)?.Dispose();
    }
}
