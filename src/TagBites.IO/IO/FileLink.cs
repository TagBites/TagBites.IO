using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    public sealed class FileLink : FileSystemStructureLink, IFileResourceLink
    {
        public override FileSystemLinkType Type => FileSystemLinkType.File;
        public new IFileLinkInfo Info => (IFileLinkInfo)base.Info;

        public string DirectoryName => FileSystem.CorrectPathInternal(PathHelper.GetDirectoryName(FullName));
        public string NameWithoutExtension => PathHelper.GetFileNameWithoutExtension(FullName);
        public string Extension => PathHelper.GetExtension(FullName);

        public FileHash Hash => Info.Hash;
        public long Length => Info.Length;
        public string ContentPath => Info.ContentPath;

        internal FileLink(FileSystem fileSystem, string fullName)
            : base(fileSystem, fullName)
        { }
        internal FileLink(FileSystem fileSystem, IFileLinkInfo info)
            : base(fileSystem, info)
        { }


        public Stream Read() => FileSystem.ReadFileInternal(this);
        public Task<Stream> ReadAsync() => FileSystem.ReadFileAsyncInternal(this);
        public void Write(Stream stream) => FileSystem.WriteFileInternal(this, stream);
        public Task WriteAsync(Stream stream) => FileSystem.WriteFileAsyncInternal(this, stream);

        public IList<FileVersionLink> GetHistoryVersions() => FileSystem.GetFileVersionsInternal(this, null);
        public Task<IList<FileVersionLink>> GetHistoryVersionsAsync() => FileSystem.GetFileVersionsAsyncInternal(this, null);
        public IList<FileVersionLink> GetHistoryVersions(DateTime since) => FileSystem.GetFileVersionsInternal(this, since);
        public Task<IList<FileVersionLink>> GetHistoryVersionsAsync(DateTime since) => FileSystem.GetFileVersionsAsyncInternal(this, since);

        //public bool TryLock(bool lockReadAccess = false, bool takeOver = false) => FileSystem.TryLockFileInternal(this, lockReadAccess, takeOver);
        //public void Unlock() => FileSystem.UnlockFileInternal();

        public bool HasEqualContent(IFileResourceLink other) => FileSystem.HasEqualContentInternal(this, other);
        public Task<bool> HasEqualContentAsync(IFileResourceLink other) => FileSystem.HasEqualContentAsyncInternal(this, other);

        protected override IFileSystemStructureLinkInfo GetInfo() => FileSystem.GetFileInfoInternal(this);
    }
}
