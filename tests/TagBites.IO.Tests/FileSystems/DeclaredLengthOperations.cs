using TagBites.IO.Operations;
using TagBites.IO.Tests.Core;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class DeclaredLengthOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
{
    public int ReadableLength { get; set; } = int.MaxValue;
    public long? DeclaredLength { get; set; }
    public bool SupportsPosition { get; set; } = true;
    public bool SupportsLinkLength { get; set; } = true;
    public long? LinkLength { get; set; }


    public override IFileSystemStructureLinkInfo? GetLinkInfo(string fullName)
    {
        var info = base.GetLinkInfo(fullName);
        return info is IFileLinkInfo { IsDirectory: not true } && (!SupportsLinkLength || LinkLength != null) ? new LinkLengthInfo(fullName, LinkLength) : info;
    }
    public override Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult(GetLinkInfo(fullName));

    public override FileAccess GetSupportedDirectAccess(FileLink file) => FileAccess.Read;
    public override Stream OpenFileStream(FileLink file, FileAccess access, bool overwrite)
    {
        var content = System.GetFile(file.FullName).ReadAllBytes();
        return new DeclaredLengthStream(content.Take(ReadableLength).ToArray(), DeclaredLength, SupportsPosition);
    }
    public override Task<Stream> OpenFileStreamAsync(FileLink file, FileAccess access, bool overwrite) => Task.FromResult(OpenFileStream(file, access, overwrite));

    private sealed class LinkLengthInfo(string fullName, long? length) : IFileLinkInfo
    {
        public string FullName { get; } = fullName;
        public bool Exists => true;
        public bool? IsDirectory => false;
        public DateTime? CreationTime => null;
        public DateTime? LastWriteTime => null;
        public bool IsHidden => false;
        public bool IsReadOnly => false;
        public string? ContentPath => null;
        public FileHash Hash => FileHash.Empty;
        public long Length => length ?? throw new NotSupportedException();
    }
}
