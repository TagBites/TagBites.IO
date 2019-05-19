using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO
{
    public sealed class FileVersionLink : IFileResourceLink
    {
        private IFileVersionLinkInfo _info;

        public FileSystem FileSystem => Source.FileSystem;
        public FileSystemLinkType Type => FileSystemLinkType.FileVersion;
        public IFileVersionLinkInfo Info => _info ??= GetInfo();
        public FileLink Source { get; }

        public string FullName => Source.FullName;
        public string Name => Source.Name;
        public string NameWithoutExtension => Source.NameWithoutExtension;
        public string Extension => Source.Extension;

        public bool Exists => Info.Exists;
        public DateTime CreationTime => ModifyTime;
        public DateTime ModifyTime { get; }

        public bool IsReadOnly => true;

        public bool CanRead => FileSystem.HasReadRightsInternal(this);
        public bool CanWrite => FileSystem.HasWriteRightsInternal(this);

        public FileHash Hash => Info.Hash;
        public long Length => Info.Length;
        public string ContentPath => Info.ContentPath;

        DateTime? IFileSystemLink.CreationTime => ModifyTime;
        DateTime? IFileSystemLink.ModifyTime => ModifyTime;

        internal FileVersionLink(FileLink source, DateTime modifyTime)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            ModifyTime = modifyTime;
        }
        internal FileVersionLink(FileLink source, IFileVersionLinkInfo info)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            _info = info ?? throw new ArgumentNullException(nameof(info));
            ModifyTime = info.ModifyTime;
        }


        public Stream Read() => FileSystem.ReadFileVersionInternal(this);
        public Task<Stream> ReadAsync() => FileSystem.ReadFileVersionAsyncInternal(this);
        public void Create(Stream stream) => FileSystem.CreateFileVersionInternal(this, stream);
        public Task CreateAsync(Stream stream) => FileSystem.CreateFileVersionAsyncInternal(this, stream);
        public void Delete() => FileSystem.DeleteFileVersionInternal(this);
        public Task DeleteAsync() => FileSystem.DeleteFileVersionAsyncInternal(this);
        public void Restore() => FileSystem.RestoreFileVersionInternal(this);
        public Task RestoreAsync() => FileSystem.RestoreFileVersionAsyncInternal(this);

        public void Refresh() => _info = GetInfo();
        internal void NeedRefresh() => _info = null;
        internal void Update(IFileVersionLinkInfo info) => _info = info;
        private IFileVersionLinkInfo GetInfo() => FileSystem.GetFileVersionInfoInternal(this);

        public void DemandReadAccess() => FileSystem.DemandReadRightsInternal(this);
        public void DemandWriteAccess() => FileSystem.DemandWriteRightsInternal(this);

        public bool HasEqualContent(IFileResourceLink other) => FileSystem.HasEqualContentInternal(this, other);
        public Task<bool> HasEqualContentAsync(IFileResourceLink other) => FileSystem.HasEqualContentAsyncInternal(this, other);

        public override string ToString() => $"{FullName}, {ModifyTime.ToString(CultureInfo.InvariantCulture)}";
        private bool Equals(FileVersionLink other)
        {
            return Equals(Source, other.Source) && ModifyTime.Equals(other.ModifyTime);
        }
        public override bool Equals(object obj)
        {
            if (obj is null)
                return false;
            if (ReferenceEquals(this, obj))
                return true;

            return obj is FileVersionLink link && Equals(link);
        }
        public override int GetHashCode()
        {
            unchecked
            {
                return ((Source != null ? Source.GetHashCode() : 0) * 397) ^ ModifyTime.GetHashCode();
            }
        }

        public static bool operator ==(FileVersionLink left, FileVersionLink right) => Equals(left, right);
        public static bool operator !=(FileVersionLink left, FileVersionLink right) => !Equals(left, right);
    }
}
