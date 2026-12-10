using TagBites.IO.Operations;

namespace TagBites.IO.Tests.FileSystems;

internal sealed class RecordingProxyOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
{
    public List<string> Items { get; } = [];

    public FileSystem Inner => System;


    public FileLink ToInner(FileLink link) => ToInnerLink(link);
    public DirectoryLink ToInner(DirectoryLink link) => ToInnerLink(link);

    public override IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite)
    {
        Items.Add(nameof(WriteFile));
        return base.WriteFile(file, stream, overwrite);
    }
    public override IFileSystemStructureLinkInfo CreateDirectory(DirectoryLink directory)
    {
        Items.Add(nameof(CreateDirectory));
        return base.CreateDirectory(directory);
    }
}
