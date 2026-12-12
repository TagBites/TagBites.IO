namespace TagBites.IO.Operations;

internal interface IFileSystemHostPathOperations
{
    bool IgnoresLetterCase { get; }
    char[] InvalidPathCharacters { get; }
    char[] InvalidNameCharacters { get; }


    string GetFileName(string path);
    string? GetDirectoryName(string path);
    string CombinePath(string path1, string path2);
    string GetComparableName(string fullName);
    FileSystemStructureLink GetStorageLink(FileSystemStructureLink link);
    bool IsValidRelativePath(string fullName, string relativePath);
    void DemandStorableName(FileSystemStructureLink link);
}
