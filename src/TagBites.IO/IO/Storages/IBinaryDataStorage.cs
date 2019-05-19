using System.IO;

namespace TagBites.IO.Storages
{
    public interface IBinaryDataStorage
    {
        Stream Read(string contentPath);
        string Write(string contentPath, Stream data);
        void Delete(string contentPath);
    }
}
