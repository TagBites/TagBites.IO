using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO.Operations
{
    /// <summary>
    /// Provides operations on local files for <see cref="FileSystem"/>.
    /// </summary>
    public class LocalFileSystemOperations : IFileSystemOperations, IFileSystemAsyncOperations, IFileSystemWatchOperations, IFileSystemPermissionsOperations
    {
        /// <summary>
        /// Returns information about a file for the specified full name.
        /// </summary>
        /// <param name="fullName">The full path of the directory or file.</param>
        /// <returns>A <see cref="IFileSystemStructureLinkInfo"/> representing information about a file/directory.</returns>
        public IFileSystemStructureLinkInfo GetLinkInfo(string fullName)
        {
            var file = new FileInfo(fullName);
            if (file.Exists)
                return new LocalFileInfo(file);

            var directory = new DirectoryInfo(fullName);
            if (directory.Exists)
                return new LocalDirectoryInfo(directory);

            return null;
        }
        /// <inheritdoc />
        public string CorrectPath(string path) => path;

        /// <inheritdoc />
        public Stream ReadFile(FileLink fileLink)
        {
            return File.OpenRead(fileLink.FullName);
        }
        /// <inheritdoc />
        public Task<Stream> ReadFileAsync(FileLink file)
        {
            return Task.FromResult(ReadFile(file));
        }
        /// <inheritdoc />
        public IFileLinkInfo WriteFile(FileLink fileLink, Stream stream)
        {
            using (var file = File.Create(fileLink.FullName))
                stream.CopyTo(file);

            return (IFileLinkInfo)GetLinkInfo(fileLink.FullName);
        }
        /// <inheritdoc />
        public Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream)
        {
            return Task.Run(() => WriteFile(file, stream));
        }
        /// <inheritdoc />
        public IFileLinkInfo MoveFile(FileLink source, FileLink destination)
        {
            File.Move(source.FullName, destination.FullName);
            return new LocalFileInfo(new FileInfo(destination.FullName));
        }
        /// <inheritdoc />
        public Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination)
        {
            return Task.Run(() => MoveFile(source, destination));
        }
        /// <inheritdoc />
        public void DeleteFile(FileLink file)
        {
            File.Delete(file.FullName);
        }
        /// <inheritdoc />
        public Task DeleteFileAsync(FileLink file)
        {
            return Task.Run(() => DeleteFile(file));
        }

        /// <inheritdoc />
        public IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
        {
            return new LocalDirectoryInfo(Directory.CreateDirectory(directory.FullName));
        }
        /// <inheritdoc />
        public Task<IFileSystemStructureLinkInfo> CreateDirectoryAsync(DirectoryLink directory)
        {
            return Task.FromResult(CreateDirectory(directory));
        }
        /// <inheritdoc />
        public IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
        {
            Directory.Move(source.FullName, destination.FullName);
            return new LocalDirectoryInfo(new DirectoryInfo(destination.FullName));
        }
        /// <inheritdoc />
        public Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination)
        {
            return Task.Run(() => MoveDirectory(source, destination));
        }
        /// <inheritdoc />
        public void DeleteDirectory(DirectoryLink directory, bool recursive)
        {
            Directory.Delete(directory.FullName, recursive);
        }
        /// <inheritdoc />
        public Task DeleteDirectoryAsync(DirectoryLink directory, bool recursive)
        {
            return Task.Run(() => DeleteDirectory(directory, recursive));
        }
        /// <inheritdoc />
        public IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            options.SearchPatternHandled = true;
            options.RecursiveHandled = true;

            var searchPattern = !options.HasSearchPattern ? "*" : options.SearchPattern;

            return ToLocalInfo(directory)
                .GetFileSystemInfos(searchPattern, options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                .Select(x => x is FileInfo fs ? (IFileSystemStructureLinkInfo)new LocalFileInfo(fs) : new LocalDirectoryInfo((DirectoryInfo)x))
                .ToList();
        }
        /// <inheritdoc />
        public Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            return Task.Run(() => GetLinks(directory, options));
        }

        /// <inheritdoc />
        public IFileSystemStructureLinkInfo UpdateMetadata(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
        {
            var inf = ToLocalInfo(link);
            var attributes = inf.Attributes;

            if (metadata.IsReadOnly.HasValue)
            {
                if (metadata.IsReadOnly.Value)
                    attributes |= FileAttributes.ReadOnly;
                else
                    attributes &= ~FileAttributes.ReadOnly;
            }

            if (metadata.IsHidden.HasValue)
            {
                if (metadata.IsHidden.Value)
                    attributes |= FileAttributes.Hidden;
                else
                    attributes &= ~FileAttributes.Hidden;
            }

            if (attributes != inf.Attributes)
            {
                File.SetAttributes(link.FullName, attributes);
                inf.Attributes = attributes;
            }

            return link.Info;
        }
        /// <inheritdoc />
        public Task<IFileSystemStructureLinkInfo> UpdateMetadataAsync(FileSystemStructureLink link, IFileSystemLinkMetadata metadata)
        {
            return Task.FromResult(UpdateMetadata(link, metadata));
        }

        /// <inheritdoc />
        public bool HasReadAccess(FileSystemStructureLink link) => true;
        /// <inheritdoc />
        public bool HasWriteAccess(FileSystemStructureLink link) => true;

        /// <inheritdoc />
        public IFileSystemLinkWatcher CreateFileWatcher(FileLink file, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(file);
        /// <inheritdoc />
        public IFileSystemLinkWatcher CreateDirectoryWatcher(DirectoryLink directory, bool recursive, Func<IFileSystemLinkWatcher> localWatcherCreator) => new LocalWatcher(directory, recursive);

        private static FileSystemInfo ToLocalInfo(FileSystemStructureLink link)
        {
            return link is FileLink f
                ? (FileSystemInfo)ToLocalInfo(f)
                : ToLocalInfo((DirectoryLink)link);
        }
        private static FileInfo ToLocalInfo(FileLink link) => (link.Info as LocalFileInfo)?.Info;
        private static DirectoryInfo ToLocalInfo(DirectoryLink link) => ((LocalDirectoryInfo)link.Info).Info;

        private class LocalFileInfo : IFileLinkInfo
        {
            private FileInfo m_info;
            private FileHash _hash;

            public FileInfo Info => m_info ??= new FileInfo(FullName);
            public string FullName { get; }
            public bool Exists => Info.Exists;
            public bool IsDirectory => false;

            public DateTime? CreationTime => Info.Exists ? (DateTime?)Info.CreationTime : null;
            public DateTime? LastWriteTime => Info.Exists ? (DateTime?)Info.LastWriteTime : null;
            public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
            public bool IsReadOnly => (Info.Attributes & FileAttributes.ReadOnly) != 0;

            public string ContentPath => FullName;
            public long Length => Info.Length;
            public FileHash Hash
            {
                get
                {
                    if (!Exists)
                        return FileHash.Empty;

                    if (_hash.IsEmpty)
                    {
                        using var stream = File.OpenRead(FullName);
                        _hash = new FileHash(FileHashAlgorithm.Md5, HashHelper.Md5(stream));
                    }

                    return _hash;
                }
            }

            public LocalFileInfo(FileInfo info)
            {
                m_info = info;
                FullName = info.FullName;
            }
        }
        private class LocalDirectoryInfo : IFileSystemStructureLinkInfo
        {
            private DirectoryInfo m_info;

            public DirectoryInfo Info => m_info ??= new DirectoryInfo(FullName);
            public string FullName { get; }
            public bool Exists => Info.Exists;
            public bool IsDirectory => true;

            public DateTime? CreationTime => Info.Exists ? (DateTime?)Info.CreationTime : null;
            public DateTime? LastWriteTime => Info.Exists ? (DateTime?)Info.LastWriteTime : null;
            public bool IsHidden => (Info.Attributes & FileAttributes.Hidden) != 0;
            public bool IsReadOnly => (Info.Attributes & FileAttributes.ReadOnly) != 0;

            public LocalDirectoryInfo(DirectoryInfo info)
            {
                m_info = info;
                FullName = info.FullName;
            }
        }
        private class LocalWatcher : FileSystemLinkWatcher
        {
            private FileSystemWatcher Watcher { get; set; }
            private readonly HashSet<string> m_pending = new HashSet<string>();

            public LocalWatcher(IFileSystemLink link, bool recursive = false)
                : base(link, recursive)
            {
                switch (link.Type)
                {
                    case FileSystemLinkType.Directory:
                        Watcher = new FileSystemWatcher(link.FullName);
                        Watcher.IncludeSubdirectories = recursive;
                        break;

                    case FileSystemLinkType.File:
                        var file = (FileLink)link;
                        Watcher = new FileSystemWatcher(file.DirectoryName, file.Name);
                        break;

                    default:
                        throw new NotSupportedException($"Watching {link.Type} is not supported.");
                }

                Watcher.Created += LocalWatcher_Created;
                Watcher.Changed += LocalWatcher_Changed;
                Watcher.Deleted += LocalWatcher_Deleted;
                Watcher.Renamed += LocalWatcher_Renamed;

                Watcher.EnableRaisingEvents = true;
            }


            private void LocalWatcher_Created(object sender, FileSystemEventArgs e) => OnCreated(e.FullPath);
            private void LocalWatcher_Changed(object sender, FileSystemEventArgs e)
            {
                var path = e.FullPath;

                lock (m_pending)
                    m_pending.Add(path);

                Task.Run(async () =>
                {
                    await Task.Delay(50).ConfigureAwait(false);

                    bool call;
                    lock (m_pending)
                        call = m_pending.Remove(path);

                    if (call)
                        OnChanged(path);
                });
            }
            private void LocalWatcher_Deleted(object sender, FileSystemEventArgs e) => OnDeleted(e.FullPath);
            private void LocalWatcher_Renamed(object sender, RenamedEventArgs e) => OnMoved(e.OldFullPath, e.FullPath);

            protected override void Dispose(bool disposing)
            {
                if (Watcher != null)
                {
                    try
                    {
                        Watcher.Dispose();
                    }
                    finally
                    {
                        Watcher = null;
                    }
                }
            }
        }
    }
}
