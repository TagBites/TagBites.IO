using System;
using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    internal class FileSystemOperationsWrapper : IFileSystemOperations, IFileSystemPermissionsOperations, IDisposable
    {
        private IFileSystemReadOperations Proxy { get; }

        public FileSystemOperationsWrapper(IFileSystemReadOperations operations)
        {
            Proxy = operations ?? throw new ArgumentNullException(nameof(operations));
        }


        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => Proxy.GetLinkInfo(fullName);
        public Stream ReadFile(FileLink file) => Proxy.ReadFile(file);
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options) => Proxy.GetLinks(directory, options);
        public string CorrectPath(string path) => Proxy.CorrectPath(path);

        public IFileLinkInfo WriteFile(FileLink file, Stream stream) => throw new NotSupportedException();
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination) => throw new NotSupportedException();
        public void DeleteFile(FileLink file) => throw new NotSupportedException();
        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory) => throw new NotSupportedException();
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination) => throw new NotSupportedException();
        public void DeleteDirectory(DirectoryLink directory, bool recursive) => throw new NotSupportedException();
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata) => throw new NotSupportedException();

        public bool HasReadAccess(FileSystemStructureLink link) => (Proxy as IFileSystemPermissionsOperations)?.HasReadAccess(link) ?? true;
        public bool HasWriteAccess(FileSystemStructureLink link) => false;

        public void Dispose() => (Proxy as IDisposable)?.Dispose();
    }
}
