using System;
using System.Threading.Tasks;

namespace TagBites.IO
{
    public interface IFileSystemLink
    {
        FileSystem FileSystem { get; }
        FileSystemLinkType Type { get; }

        string FullName { get; }
        string Name { get; }

        bool Exists { get; }
        DateTime? CreationTime { get; }
        DateTime? ModifyTime { get; }

        bool IsReadOnly { get; }

        bool CanRead { get; }
        bool CanWrite { get; }


        void Delete();
        Task DeleteAsync();

        void Refresh();

        void DemandReadAccess();
    }
}
