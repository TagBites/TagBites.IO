using System;
using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    internal class FileSystemReadOperationsWrapper : IFileSystemOperations, IFileSystemPermissionsOperations, IDisposable
    {
        private IFileSystemReadOperations Proxy { get; }

        public FileSystemReadOperationsWrapper(IFileSystemReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
        public Stream ReadFile(FileLink file) => Proxy.ReadFile(file);
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Proxy.GetLinks(directory, options);
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public IFileLinkInfo WriteFile(FileLink file, Stream stream)
        {
            if (Proxy is IFileSystemOperations operations)
                return operations.WriteFile(file, stream);

            throw new NotSupportedException();
        }
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination)
        {
            if (Proxy is IFileSystemOperations operations)
                return operations.MoveFile(source, destination);

            throw new NotSupportedException();
        }
        public void DeleteFile(FileLink file)
        {
            if (Proxy is IFileSystemOperations operations)
                operations.DeleteFile(file);
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
        {
            if (Proxy is IFileSystemOperations operations)
                return operations.CreateDirectory(directory);

            throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
        {
            if (Proxy is IFileSystemOperations operations)
                return operations.MoveDirectory(source, destination);

            throw new NotSupportedException();
        }
        public void DeleteDirectory(DirectoryLink directory, bool recursive)
        {
            if (Proxy is IFileSystemOperations operations)
                operations.DeleteDirectory(directory, recursive);
            else
                throw new NotSupportedException();
        }
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
        {
            if (Proxy is IFileSystemOperations operations)
                return operations.UpdateMetadata(link, metadata);

            throw new NotSupportedException();
        }

        public bool HasReadAccess(FileSystemStructureLink link) => (Proxy as IFileSystemPermissionsOperations)?.HasReadAccess(link) ?? true;
        public bool HasWriteAccess(FileSystemStructureLink link) => (Proxy as IFileSystemPermissionsOperations)?.HasWriteAccess(link) ?? true;

        public void Dispose() => (Proxy as IDisposable)?.Dispose();
    }
}
