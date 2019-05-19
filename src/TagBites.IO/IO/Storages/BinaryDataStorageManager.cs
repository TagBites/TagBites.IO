using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TagBites.IO.Storages
{
    public class BinaryDataStorageManager
    {
        private readonly List<StorageInfo> m_storages = new List<StorageInfo>();


        public string CreateDefault(Stream data)
        {
            if (m_storages.Count == 0)
                throw new Exception("No storage defined.");

            var item = m_storages[0];
            var path = item.Storage.Write(null, data);

            if (!path.StartsWith(item.Prefix))
                path = item.Prefix + path;

            return path;
        }
        public Stream Read(string contentPathWithStoragePrefix)
        {
            var item = GetStorage(contentPathWithStoragePrefix, out var contentPathInStorage);
            if (item.Storage == null)
                return null;

            return item.Storage.Read(contentPathInStorage);
        }
        public string Write(string contentPathWithStoragePrefix, Stream data)
        {
            var item = GetStorage(contentPathWithStoragePrefix, out var contentPathInStorage);
            if (item.Storage == null)
                throw new Exception($"Storage not found for path: '{contentPathWithStoragePrefix}'.");

            var path = item.Storage.Write(contentPathInStorage, data);
            if (!path.StartsWith(item.Prefix))
                path = item.Prefix + path;

            return path;
        }
        public void Delete(string contentPathWithStoragePrefix)
        {
            var item = GetStorage(contentPathWithStoragePrefix, out var contentPathInStorage);
            if (item.Storage == null)
                throw new Exception($"Storage not found for path: '{contentPathWithStoragePrefix}'.");

            item.Storage.Delete(contentPathInStorage);
        }

        public void RegisterStorage(string prefix, IBinaryDataStorage storage)
        {
            if (string.IsNullOrEmpty(prefix))
                throw new ArgumentException("Value cannot be null or empty.", nameof(prefix));
            if (storage == null)
                throw new ArgumentNullException(nameof(storage));
            if (m_storages.Any(x => string.Equals(x.Prefix, prefix, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"Storage with prefix '{prefix}' is already registered.", nameof(prefix));

            m_storages.Add(new StorageInfo(prefix, storage));
        }
        private StorageInfo GetStorage(string contentPathWithStoragePrefix, out string contentPathInStorage)
        {
            contentPathInStorage = null;

            if (!string.IsNullOrEmpty(contentPathWithStoragePrefix))
                for (var i = 0; i < m_storages.Count; i++)
                {
                    if (contentPathWithStoragePrefix.StartsWith(m_storages[i].Prefix))
                    {
                        contentPathInStorage = contentPathWithStoragePrefix.Substring(m_storages[i].Prefix.Length);
                        return m_storages[i];
                    }
                }

            return null;
        }

        private class StorageInfo
        {
            public string Prefix { get; }
            public IBinaryDataStorage Storage { get; }

            public StorageInfo(string prefix, IBinaryDataStorage storage)
            {
                Prefix = prefix;
                Storage = storage;
            }
        }
    }
}
