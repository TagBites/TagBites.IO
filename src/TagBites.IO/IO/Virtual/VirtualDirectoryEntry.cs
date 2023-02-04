#pragma warning disable CS1591

namespace TagBites.IO.Virtual;

[PublicAPI]
public readonly struct VirtualDirectoryEntry
{
    public string Name { get; }
    internal object Value { get; }

    public VirtualDirectoryEntry(string name, VirtualDirectory directory)
    {
        Value = directory;
        Name = name;
    }
    public VirtualDirectoryEntry(string name, IFileSystemLink link)
    {
        Value = link;
        Name = name;
    }
}
