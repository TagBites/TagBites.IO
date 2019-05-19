using System.IO;
using System.Threading.Tasks;

namespace TagBites.IO
{
    public interface IFileResourceLink : IFileSystemLink
    {
        string NameWithoutExtension { get; }
        string Extension { get; }

        FileHash Hash { get; }
        long Length { get; }
        string ContentPath { get; }


        Stream Read();
        Task<Stream> ReadAsync();

        bool HasEqualContent(IFileResourceLink other);
        Task<bool> HasEqualContentAsync(IFileResourceLink other);
    }
}
