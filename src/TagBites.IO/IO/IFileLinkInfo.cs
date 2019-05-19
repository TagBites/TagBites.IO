namespace TagBites.IO
{
    public interface IFileLinkInfo : IFileSystemStructureLinkInfo
    {
        //IFileLinkLockInfo LockInfo { get; }

        string ContentPath { get; }
        FileHash Hash { get; }
        long Length { get; }
    }
}
