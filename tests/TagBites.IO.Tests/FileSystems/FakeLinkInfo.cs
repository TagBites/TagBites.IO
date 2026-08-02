namespace TagBites.IO.Tests.FileSystems;

internal class FakeLinkInfo(string fullName, bool? isDirectory) : IFileSystemStructureLinkInfo
{
    public string FullName { get; } = fullName;
    public bool? IsDirectory { get; } = isDirectory;
    public bool Exists => true;
    public DateTime? CreationTime => null;
    public DateTime? LastWriteTime => null;
    public bool IsHidden => false;
    public bool IsReadOnly => false;
}
