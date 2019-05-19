using System.Collections.Generic;
using System.IO;

namespace TagBites.IO.Operations
{
    public interface IFileSystemReadOperations
    {
        IFileSystemStructureLinkInfo GetLinkInfo(string fullName);

        Stream ReadFile(FileLink file);

        IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options);

        string CorrectPath(string path);
    }
}
