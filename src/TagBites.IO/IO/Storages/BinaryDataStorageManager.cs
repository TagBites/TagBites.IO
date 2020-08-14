using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// ReSharper disable MemberCanBeProtected.Global
// ReSharper disable MemberCanBePrivate.Global

namespace TagBites.IO.Storages
{
    /// <summary>
    /// Provides a manager functionality for <see cref="IBinaryDataStorage"/> objects.
    /// </summary>
    public class BinaryDataStorageManager
    {
        /// <summary>
        /// Gets list of registered storages.
        /// </summary>
        public IList<BinaryDataStorageInfo> Storages { get; private set; } = Array.Empty<BinaryDataStorageInfo>();


        /// <summary>
        /// Reads the data from storage related to resource content path.
        /// </summary>
        /// <param name="resource">The resource.</param>
        /// <returns>A <see cref="Stream"/> object representing a read-only stream for specified <paramref name="resource"/> or <code>null</code>.</returns>
        public Stream Read(IFileResourceLink resource)
        {
            var contentPath = resource.ContentPath;

            var item = GetStorage(contentPath, out var contentPathInStorage);
            if (item.Storage == null)
                throw CreateStorageNotFoundException(contentPath);

            return item.Storage.Read(contentPathInStorage);
        }
        /// <summary>
        /// Reads the data from storage related to resource content path.
        /// </summary>
        /// <param name="contentPath">The content path.</param>
        /// <returns>A <see cref="Stream"/> object representing a read-only stream for specified <paramref name="contentPath"/> or <code>null</code>.</returns>
        public Stream Read(string contentPath)
        {
            var item = GetStorage(contentPath, out var contentPathInStorage);
            if (item.Storage == null)
                throw CreateStorageNotFoundException(contentPath);

            return item.Storage.Read(contentPathInStorage);
        }

        /// <summary>
        /// Writes the data to preferred storage.
        /// </summary>
        /// <param name="resource">The resource.</param>
        /// <param name="data">The stream from which the content is written.</param>
        /// <returns>A <see cref="string"/> representing a content path to written data.</returns>
        public string Write(IFileResourceLink resource, Stream data)
        {
            var extension = resource.Extension;

            var storage = GetPreferredStorage(resource);
            if (storage.Storage == null)
                throw CreatePreferredStorageNotFoundException(resource);

            var path = storage.Storage.Write(extension, data);
            if (!path.StartsWith(storage.Prefix))
                path = storage.Prefix + path;

            return path;
        }

        /// <summary>
        /// Deletes the data from storage related to resource content path.
        /// </summary>
        /// <param name="resource">The resource.</param>
        public bool Delete(IFileResourceLink resource)
        {
            var contentPath = resource.ContentPath;

            var item = GetStorage(contentPath, out var contentPathInStorage);
            if (item.Storage == null)
                throw CreateStorageNotFoundException(contentPath);

            return item.Storage.Delete(contentPathInStorage);
        }
        /// <summary>
        /// Deletes the data from storage related to content path.
        /// </summary>
        /// <param name="contentPath">The content path.</param>
        public bool Delete(string contentPath)
        {
            var item = GetStorage(contentPath, out var contentPathInStorage);
            if (item.Storage == null)
                throw CreateStorageNotFoundException(contentPath);

            return item.Storage.Delete(contentPathInStorage);
        }

        /// <summary>
        /// Registers the specified binary data storage for defined prefix.
        /// </summary>
        /// <param name="prefix">The prefix for the <paramref name="storage"/>.</param>
        /// <param name="storage">A <see cref="IBinaryDataStorage"/> object providing read, write and delete operations.</param>
        public void RegisterStorage(string prefix, IBinaryDataStorage storage)
        {
            if (string.IsNullOrEmpty(prefix))
                throw new ArgumentException("Value cannot be null or empty.", nameof(prefix));
            if (storage == null)
                throw new ArgumentNullException(nameof(storage));
            if (Storages.Any(x => string.Equals(x.Prefix, prefix, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException($"Storage with prefix '{prefix}' is already registered.", nameof(prefix));

            var storages = Storages.ToList();
            storages.Add(new BinaryDataStorageInfo(prefix, storage));

            Storages = storages.AsReadOnly();
        }

        /// <summary>
        /// Gets a current storage for specified resource.
        /// </summary>
        /// <param name="resource">The resource.</param>
        /// <returns>A <see cref="BinaryDataStorageInfo"/> representing an preferred storage info.</returns>
        public BinaryDataStorageInfo GetCurrentStorage(IFileResourceLink resource)
        {
            return GetCurrentStorage(resource, true);
        }
        private BinaryDataStorageInfo GetCurrentStorage(IFileResourceLink resource, bool throwException)
        {
            var contentPath = resource.ContentPath;

            if (!string.IsNullOrEmpty(contentPath))
            {
                var storage = GetStorage(contentPath);
                if (storage == null && throwException)
                    throw CreateStorageNotFoundException(contentPath);

                return storage;
            }

            return null;
        }

        /// <summary>
        /// Gets a preferred storage for specified resource.
        /// </summary>
        /// <param name="resource">The resource.</param>
        /// <returns>A <see cref="BinaryDataStorageInfo"/> representing an preferred storage info.</returns>
        public virtual BinaryDataStorageInfo GetPreferredStorage(IFileResourceLink resource)
        {
            var current = GetCurrentStorage(resource, false);
            if (current != null)
                return current;

            var storages = Storages;
            return storages.Count != 0 ? storages[0] : null;
        }

        private BinaryDataStorageInfo GetStorage(string contentPathWithStoragePrefix)
        {
            if (!string.IsNullOrEmpty(contentPathWithStoragePrefix))
            {
                // ReSharper disable once ForCanBeConvertedToForeach
                // ReSharper disable once LoopCanBeConvertedToQuery
                for (var i = 0; i < Storages.Count; i++)
                    if (contentPathWithStoragePrefix.StartsWith(Storages[i].Prefix))
                        return Storages[i];
            }

            return null;
        }
        private BinaryDataStorageInfo GetStorage(string contentPathWithStoragePrefix, out string contentPathInStorage)
        {
            contentPathInStorage = null;

            if (!string.IsNullOrEmpty(contentPathWithStoragePrefix))
            {
                // ReSharper disable once ForCanBeConvertedToForeach
                for (var i = 0; i < Storages.Count; i++)
                {
                    if (contentPathWithStoragePrefix.StartsWith(Storages[i].Prefix))
                    {
                        contentPathInStorage = contentPathWithStoragePrefix.Substring(Storages[i].Prefix.Length);
                        return Storages[i];
                    }
                }
            }

            return null;
        }

        private static BinaryDataStorageNotFoundException CreateStorageNotFoundException(string contentPath)
        {
            return new BinaryDataStorageNotFoundException($"Storage not found for path \"{contentPath}\".");
        }
        private static BinaryDataStorageNotFoundException CreatePreferredStorageNotFoundException(IFileResourceLink resource)
        {
            return new BinaryDataStorageNotFoundException($"Preferred storage not found for {resource.FullName}.");
        }
    }
}
