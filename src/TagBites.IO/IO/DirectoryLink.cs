using System.Collections.Generic;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    public sealed class DirectoryLink : FileSystemStructureLink
    {
        public override FileSystemLinkType Type => FileSystemLinkType.Directory;

        internal DirectoryLink(FileSystem fileSystem, string fullName)
            : base(fileSystem, fullName)
        { }
        internal DirectoryLink(FileSystem fileSystem, IFileSystemStructureLinkInfo info)
            : base(fileSystem, info)
        { }


        public FileSystemStructureLink GetExistingLink(string relativeFullName) => FileSystem.GetExisting(PathHelper.Combine(FullName, relativeFullName));
        public FileLink GetFile(string relativeFileName) => FileSystem.GetFile(PathHelper.Combine(FullName, relativeFileName));
        public DirectoryLink GetDirectory(string relativeDirectoryName) => FileSystem.GetDirectory(PathHelper.Combine(FullName, relativeDirectoryName));

        public void Create() => FileSystem.CreateDirectoryInternal(this);
        public Task CreateAsync() => FileSystem.CreateDirectoryAsyncInternal(this);
        public void Delete(bool recursive = false) => FileSystem.DeleteDirectoryInternal(this, recursive);
        public Task DeleteAsync(bool recursive = false) => FileSystem.DeleteDirectoryAsyncInternal(this, recursive);

        public IList<FileLink> GetFiles(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<FileLink>(this, searchPattern, recursive);
        public Task<IList<FileLink>> GetFilesAsync(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<FileLink>(this, searchPattern, recursive);
        public IList<DirectoryLink> GetDirectories(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<DirectoryLink>(this, searchPattern, recursive);
        public Task<IList<DirectoryLink>> GetDirectoriesAsync(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<DirectoryLink>(this, searchPattern, recursive);
        public IList<FileSystemStructureLink> GetLinks(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksInternal<FileSystemStructureLink>(this, searchPattern, recursive);
        public Task<IList<FileSystemStructureLink>> GetLinksAsync(string searchPattern = null, bool recursive = false) => FileSystem.GetLinksAsyncInternal<FileSystemStructureLink>(this, searchPattern, recursive);

        public IFileSystemLinkWatcher CreateWatcher(bool recursive = false) => FileSystem.CreateDirectoryWatcherInternal(this, recursive);

        protected override IFileSystemStructureLinkInfo GetInfo() => FileSystem.GetDirectoryInfoInternal(this);
    }
}
