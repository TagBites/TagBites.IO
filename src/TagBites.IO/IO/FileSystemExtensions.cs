using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    public static class FileSystemExtensions
    {
        public static string ReadAllText(this IFileResourceLink source) => ReadAllText(source, Encoding.UTF8);
        public static string ReadAllText(this IFileResourceLink source, Encoding encoding)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            using var stream = source.Read();
            using var reader = new StreamReader(stream, encoding);
            return reader.ReadToEnd();
        }
        public static Task<string> ReadAllTextAsync(this IFileResourceLink source) => ReadAllTextAsync(source, Encoding.UTF8);
        public static async Task<string> ReadAllTextAsync(this IFileResourceLink source, Encoding encoding)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            using var stream = await source.ReadAsync().ConfigureAwait(false);
            using var reader = new StreamReader(stream, encoding);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        public static void WriteAllText(this FileLink source, string content) => WriteAllText(source, content, Encoding.UTF8);
        public static void WriteAllText(this FileLink source, string content, Encoding encoding)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (content == null)
                throw new ArgumentNullException(nameof(content));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            using var ms = new MemoryStream(encoding.GetBytes(content));
            source.Write(ms);
        }
        public static Task WriteAllTextAsync(this FileLink source, string content) => WriteAllTextAsync(source, content, Encoding.UTF8);
        public static async Task WriteAllTextAsync(this FileLink source, string content, Encoding encoding)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (content == null)
                throw new ArgumentNullException(nameof(content));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            using var ms = new MemoryStream(encoding.GetBytes(content));
            await source.WriteAsync(ms);
        }

        public static FileSystemStructureLink Rename(this FileSystemStructureLink source, string newName)
        {
            var destination = GetRenamedLink(source, newName);
            if (source == destination)
                return source;

            if (source.Type == FileSystemLinkType.File)
                ((FileLink)source).Move((FileLink)destination);
            else
                ((DirectoryLink)source).MoveTo((DirectoryLink)destination);

            return destination;
        }
        public static async Task<FileSystemStructureLink> RenameAsync(this FileSystemStructureLink source, string newName)
        {
            var destination = GetRenamedLink(source, newName);
            if (source == destination)
                return source;

            if (source.Type == FileSystemLinkType.File)
                await ((FileLink)source).MoveAsync((FileLink)destination).ConfigureAwait(false);
            else
                await ((DirectoryLink)source).MoveToAsync((DirectoryLink)destination).ConfigureAwait(false);

            return destination;
        }
        private static FileSystemStructureLink GetRenamedLink(this FileSystemStructureLink source, string newName)
        {
            PathHelper.ArgumentIsValidFileName(newName, nameof(newName));

            var parent = source.Parent;
            if (parent != null)
            {
                return source.Type == FileSystemLinkType.File
                    ? (FileSystemStructureLink)parent.GetFile(newName)
                    : parent.GetDirectory(newName);
            }

            return source.Type == FileSystemLinkType.File
                ? (FileSystemStructureLink)source.FileSystem.GetFile(newName)
                : source.FileSystem.GetDirectory(newName);
        }

        public static void Move(this FileLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static void Move(this FileLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static void Move(this FileLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        public static void Move(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static void Move(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static void Move(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        public static Task MoveAsync(this FileLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task MoveAsync(this FileLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task MoveAsync(this FileLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }

        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveTo(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveTo(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferTo(source, destination, options);
        }
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveToAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveToAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferToAsync(source, destination, options);
        }

        public static void Copy(this IFileResourceLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static void Copy(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static void Copy(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        public static void Copy(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static void Copy(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static void Copy(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }

        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyTo(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyTo(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferTo(source, destination, options);
        }
        public static Task<FileSystemStructureLink> CopyToAsync(this IFileSystemLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyToAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        public static Task<FileSystemStructureLink> CopyToAsync(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyToAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        public static Task<FileSystemStructureLink> CopyToAsync(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferToAsync(source, destination, options);
        }

        internal static void SyncWith(this IFileSystemLink source, FileSystemStructureLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };

            if (destination is DirectoryLink dd)
            {
                if (source is DirectoryLink sd)
                    FileSystem.Transfer(sd, dd, options);
                else
                    FileSystem.Transfer((IFileResourceLink)source, dd.GetFile(source.Name), options);
            }
            else
                FileSystem.Transfer((IFileResourceLink)source, (FileLink)destination, options);
        }
        public static void SyncWith(this DirectoryLink source, DirectoryLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };

            FileSystem.Transfer(source, destination, options);
        }
        public static void SyncWith(this IFileResourceLink source, FileLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Synch)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        public static Task SyncWithAsync(this DirectoryLink source, DirectoryLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        public static Task SyncWithAsync(this IFileResourceLink source, FileLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Synch)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }

        private static FileSystemConflictResolveDelegate GetOverwriteResolver(bool overwrite)
        {
            return (s, d) => overwrite ? FileSystemConflictResolveMode.Overwrite : FileSystemConflictResolveMode.Error;
        }
    }
}
