using System;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    public abstract class FileSystemStructureLink : IFileSystemLink
    {
        private DirectoryLink _parent;
        private IFileSystemStructureLinkInfo _info;

        public FileSystem FileSystem { get; }
        public abstract FileSystemLinkType Type { get; }
        public IFileSystemStructureLinkInfo Info => _info ?? (_info =  GetInfo());
        public DirectoryLink Parent
        {
            get
            {
                if (_parent == null)
                    _parent = FileSystem.GetParentDirectoryLinkInternal(FullName);

                return _parent;
            }
            internal set => _parent = value;
        }
        public string ParentFullName
        {
            get
            {
                var p = PathHelper.GetDirectoryName(FullName);
                if (string.IsNullOrEmpty(p))
                    return null;
                return FileSystem.CorrectPathInternal(p);
            }
        }

        public string FullName { get; }
        public string Name
        {
            get
            {
                var name = PathHelper.GetFileName(FullName);
                if (string.IsNullOrEmpty(name) && Type == FileSystemLinkType.Directory)
                    return FullName;
                return name;
            }
        }

        internal bool FullNameExists => Exists || ExistsAsDifferentResource;
        public bool ExistsAsDifferentResource => Info is FileSystem.ExistsAsDifferentFileSystemLinkInfo;
        public bool Exists => Info.Exists;
        public DateTime? CreationTime => Info.CreationTime;
        public DateTime? ModifyTime => Info.LastWriteTime;

        public virtual bool IsReadOnly => Info.IsReadOnly;
        public bool IsHidden => Info.IsHidden;

        public bool CanRead => FileSystem.HasReadRightsInternal(this);
        public bool CanWrite => FileSystem.HasWriteRightsInternal(this);

        protected FileSystemStructureLink(FileSystem fileSystem, string fullName)
        {
            FileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
        }
        protected FileSystemStructureLink(FileSystem fileSystem, IFileSystemStructureLinkInfo info)
        {
            _info = info ?? throw new ArgumentNullException(nameof(info));
            FileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            FullName = FileSystem.CorrectPathInternal(info.FullName);
        }


        public void Delete()
        {
            if (this is FileLink f)
                FileSystem.DeleteFileInternal(f);
            else
                FileSystem.DeleteDirectoryInternal((DirectoryLink)this, false);
        }
        public Task DeleteAsync()
        {
            if (this is FileLink f)
                return FileSystem.DeleteFileAsyncInternal(f);

            return FileSystem.DeleteDirectoryAsyncInternal((DirectoryLink)this, false);
        }

        public void UpdateMetadata(IFileSystemLinkMetadata metadata) => FileSystem.UpdateMetadataInternal(this, metadata);
        public Task UpdateMetadataAsync(IFileSystemLinkMetadata metadata) => FileSystem.UpdateMetadataAsyncInternal(this, metadata);

        public IFileSystemLinkWatcher CreateWatcher()
        {
            return this is FileLink f
                ? FileSystem.CreateFileWatcherInternal(f)
                : FileSystem.CreateDirectoryWatcherInternal((DirectoryLink)this, false);
        }

        public void Refresh() => _info = GetInfo();
        internal void NeedRefresh() => _info = null;
        internal void Update(IFileSystemStructureLinkInfo info)
        {
            if (FileSystem.CorrectPathInternal(info.FullName) != FullName)
                throw new Exception("Different full name in IFileSystemStructureLinkInfo.FullName.");

            //_parent = null;
            _info = info;
        }
        protected abstract IFileSystemStructureLinkInfo GetInfo();

        public void DemandReadAccess() => FileSystem.DemandReadRightsInternal(this);
        public void DemandWriteAccess() => FileSystem.DemandWriteRightsInternal(this);

        public bool IsParentOf(FileSystemStructureLink link)
        {
            var prefix = !FullName.EndsWith("/") ? FullName + "/" : FullName;
            return link.FullName.StartsWith(prefix);
        }
        public string GetRelativeNameTo(DirectoryLink parent)
        {
            var prefix = !parent.FullName.EndsWith("/") ? parent.FullName + "/" : parent.FullName;
            if (!FullName.StartsWith(prefix))
                return null;

            return FullName.Remove(0, prefix.Length);
        }

        public override string ToString() => FullName;
        public override bool Equals(object obj)
        {
            if (obj is null)
                return false;
            if (ReferenceEquals(this, obj))
                return true;
            if (obj.GetType() != GetType())
                return false;

            var other = (FileSystemStructureLink)obj;
            return Equals(FileSystem, other.FileSystem) && string.Equals(FullName, other.FullName);
        }
        public override int GetHashCode()
        {
            unchecked
            {
                return ((FileSystem != null ? FileSystem.GetHashCode() : 0) * 397)
                       ^ (FullName != null ? FullName.GetHashCode() : 0)
                       ^ Type.GetHashCode();
            }
        }

        public static bool operator ==(FileSystemStructureLink left, FileSystemStructureLink right) => Equals(left, right);
        public static bool operator !=(FileSystemStructureLink left, FileSystemStructureLink right) => !Equals(left, right);
    }
}
