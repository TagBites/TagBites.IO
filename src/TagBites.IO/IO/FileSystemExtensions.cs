using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TagBites.Utils;

namespace TagBites.IO
{
    /// <summary>
    /// Provides extension methods for the file system classes.
    /// </summary>
    public static class FileSystemExtensions
    {
        /// <summary>
        /// Opens a file, reads all bytes in the file into a byte[], and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <returns>A <see cref="string"/> containing all bytes in the file.</returns>
        public static byte[] ReadAllBytes(this IFileResourceLink source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (source.Length == 0)
                return Array.Empty<byte>();

            using var stream = source.Read();

            var length = stream.Length;
            if (length > int.MaxValue)
                throw new IOException("To large file.");

            var offset = 0;
            var count = (int)length;
            var buffer = new byte[count];

            for (int num; count > 0; count -= num)
            {
                num = stream.Read(buffer, offset, count);
                if (num == 0)
                    throw new IOException("End of file.");
                offset += num;
            }

            return buffer;
        }
        /// <summary>
        /// Asynchronously opens a file, reads all bytes in the file into a byte[], and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains s <see cref="byte[]"/> containing all bytes in the file.</returns>
        public static async Task<byte[]> ReadAllBytesAsync(this IFileResourceLink source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (source.Length == 0)
                return Array.Empty<byte>();

            using var stream = await source.ReadAsync().ConfigureAwait(false);
            var length = stream.Length;
            if (length > int.MaxValue)
                throw new IOException("To large file.");

            var offset = 0;
            var count = (int)length;
            var buffer = new byte[count];

            for (int num; count > 0; count -= num)
            {
                num = await stream.ReadAsync(buffer, offset, count).ConfigureAwait(false);
                if (num == 0)
                    throw new IOException("End of file.");
                offset += num;
            }

            return buffer;
        }

        /// <summary>
        /// Opens a text file, reads all the text in the file into a string, and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <returns>A <see cref="string"/> containing all text in the file.</returns>
        public static string ReadAllText(this IFileResourceLink source) => ReadAllText(source, Encoding.UTF8);
        /// <summary>
        /// Opens a file, reads all text in the file into a string with the specified encoding, and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <param name="encoding">The encoding applied to the contents of the file.</param>
        /// <returns>A <see cref="string"/> containing all text in the file.</returns>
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
        /// <summary>
        /// Asynchronously opens a text file, reads all the text in the file into a string, and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains s <see cref="string"/> containing all text in the file.</returns>
        public static Task<string> ReadAllTextAsync(this IFileResourceLink source) => ReadAllTextAsync(source, Encoding.UTF8);
        /// <summary>
        /// Asynchronously opens a file, reads all text in the file into a string with the specified encoding, and then closes the file.
        /// </summary>
        /// <param name="source">The link to the file/file version.</param>
        /// <param name="encoding">The encoding applied to the contents of the file.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains s <see cref="string"/> containing all text in the file.</returns>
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

        /// <summary>
        /// Creates a new file, write the contents to the file, and then closes the file. If the target file already exists, it is overwritten.
        /// </summary>
        /// <param name="source">The link to the file.</param>
        /// <param name="content">The string to write to the file.</param>
        public static void WriteAllText(this FileLink source, string content) => WriteAllText(source, content, Encoding.UTF8);
        /// <summary>
        /// Creates a new file, writes the specified string to the file using the specified encoding, and then closes the file. If the target file already exists, it is overwritten.
        /// </summary>
        /// <param name="source">The link to the file.</param>
        /// <param name="content">The string to write to the file.</param>
        /// <param name="encoding">The encoding to apply to the string.</param>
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
        /// <summary>
        /// Asynchronously creates a new file, write the contents to the file, and then closes the file. If the target file already exists, it is overwritten.
        /// </summary>
        /// <param name="source">The link to the file.</param>
        /// <param name="content">The string to write to the file.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task WriteAllTextAsync(this FileLink source, string content) => WriteAllTextAsync(source, content, Encoding.UTF8);
        /// <summary>
        /// Asynchronously creates a new file, writes the specified string to the file using the specified encoding, and then closes the file. If the target file already exists, it is overwritten.
        /// </summary>
        /// <param name="source">The link to the file.</param>
        /// <param name="content">The string to write to the file.</param>
        /// <param name="encoding">The encoding to apply to the string.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static async Task WriteAllTextAsync(this FileLink source, string content, Encoding encoding)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (content == null)
                throw new ArgumentNullException(nameof(content));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            using var ms = new MemoryStream(encoding.GetBytes(content));
            await source.WriteAsync(ms).ConfigureAwait(false);
        }

        /// <summary>
        /// Renames a specified file/directory.
        /// </summary>
        /// <param name="source">The link to the file/directory to rename.</param>
        /// <param name="newName">A <see cref="string"/> containing a new name for <paramref name="source"/>.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the renamed file/directory.</returns>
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
        /// <summary>
        /// Asynchronously renames a specified file/directory.
        /// </summary>
        /// <param name="source">The link to the file/directory to rename.</param>
        /// <param name="newName">A <see cref="string"/> containing a new name for <paramref name="source"/>.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the renamed file/directory.</returns>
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
        /// <summary>
        /// Returns a renamed link to specified file/directory.
        /// </summary>
        /// <param name="source">The link to the file/directory.</param>
        /// <param name="newName">A <see cref="string"/> object representing a new name of <paramref name="source"/>.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the renamed file/directory.</returns>
        private static FileSystemStructureLink GetRenamedLink(this FileSystemStructureLink source, string newName)
        {
            PathHelper.ArgumentIsValidFileName(newName, nameof(newName));

            var parent = source.Parent;
            if (parent != null)
            {
                return source.Type == FileSystemLinkType.File
                    ? parent.GetFile(newName)
                    : parent.GetDirectory(newName);
            }

            return source.Type == FileSystemLinkType.File
                ? source.FileSystem.GetFile(newName)
                : source.FileSystem.GetDirectory(newName);
        }

        /// <summary>
        /// Moves a specified file to a new location, providing the option to specify a new file name. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination file can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this FileLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Moves a specified file to a new location, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this FileLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Moves a specified file to a new location, providing the option to specify a new file name
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this FileLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Moves a specified directory to a new location, providing the option to specify a new directory name. Overwriting a directory of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Moves a specified directory to a new location, providing the option to specify a new directory name.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Move(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Moves a specified directory to a new location, providing the option to specify a new directory name.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Move(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Asynchronously moves a specified file to a new location, providing the option to specify a new file name. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination file can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this FileLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified file to a new location, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this FileLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified file to a new location, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file to move.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this FileLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        /// <summary>
        /// Asynchronously moves a specified directory to a new location, providing the option to specify a new directory name. Overwriting a directory of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified directory to a new location, providing the option to specify a new directory name.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode"></param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified directory to a new location, providing the option to specify a new directory name.
        /// </summary>
        /// <param name="source">The link to the directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflict</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task MoveAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }

        /// <summary>
        /// Moves a specified file/directory to a new location, providing the option to specify a new file name. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the file/directory in the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveTo(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Moves a specified file/directory to a new directory, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveTo(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Moves a specified file/directory to a new directory, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink MoveTo(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferTo(source, destination, options);
        }
        /// <summary>
        /// Asynchronously moves a specified file/directory to a new directory, providing the option to specify a new file name. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the file/directory in the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveToAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified file/directory to a new directory, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return MoveToAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously moves a specified file/directory to a new directory, providing the option to specify a new file name.
        /// </summary>
        /// <param name="source">The link to the file/directory to move.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
        public static Task<FileSystemStructureLink> MoveToAsync(this FileSystemStructureLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Move)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferToAsync(source, destination, options);
        }

        /// <summary>
        /// Copies an existing file/file version to a new file. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination file can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this IFileResourceLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Copies an existing file/file version to a new file.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Copies an existing file/file version to a new file.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Copies an existing directory to a new directory. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Copies an existing directory to a new directory.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            Copy(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Copies an existing directory to a new directory.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void Copy(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Asynchronously copies an existing file/file version to a new file. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination file can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing file/file version to a new file.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing file/file version to a new file.
        /// </summary>
        /// <param name="source">The link to the file/file version to copy.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task CopyAsync(this IFileResourceLink source, FileLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        /// <summary>
        /// Asynchronously copies an existing directory to a new directory. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing directory to a new directory.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns></returns>
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing directory to a new directory.
        /// </summary>
        /// <param name="source">The link to the directory to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task CopyAsync(this DirectoryLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferAsync(source, destination, options);
        }

        /// <summary>
        /// Copies an existing file/directory/file version to a new directory. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the file/directory/file version in the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyTo(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Copies an existing file/directory/file version to a new directory.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyTo(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Copies an existing file/directory/file version to a new directory.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>A <see cref="FileSystemStructureLink"/> object representing the link to the moved file/directory.</returns>
        public static FileSystemStructureLink CopyTo(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveDelegate conflictResolver, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var options = new FileSystem.TransferOptions(FileSystemLinkTransferMode.Copy)
            {
                ConflictResolver = conflictResolver,
                ExceptionResolver = exceptionResolver
            };
            return FileSystem.TransferTo(source, destination, options);
        }
        /// <summary>
        /// Asynchronously copies an existing file/directory/file version to a new directory. Overwriting a file of the same name is allowed.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="overwrite"><see langword="true" /> if the file/directory/file version in the destination directory can be overwritten; otherwise, <see langword="false" />.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
        public static Task<FileSystemStructureLink> CopyToAsync(this IFileSystemLink source, DirectoryLink destination, bool overwrite = false, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyToAsync(source, destination, GetOverwriteResolver(overwrite), exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing file/directory/file version to a new directory.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolveMode">The file system conflict resolve mode.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
        public static Task<FileSystemStructureLink> CopyToAsync(this IFileSystemLink source, DirectoryLink destination, FileSystemConflictResolveMode conflictResolveMode, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            return CopyToAsync(source, destination, (x, y) => conflictResolveMode, exceptionResolver);
        }
        /// <summary>
        /// Asynchronously copies an existing file/directory/file version to a new directory.
        /// </summary>
        /// <param name="source">The link to the file/directory/file version to copy.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="conflictResolver">The delegate to resolve conflicts.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation. The value of the <cref name="Task{TResult}" /> parameter contains a link to the moved file/directory.</returns>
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
        /// <summary>
        /// Synchronize source directory with destination directory.
        /// </summary>
        /// <param name="source">The link to the directory to synchronize.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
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
        /// <summary>
        /// Synchronize source directory with destination directory.
        /// </summary>
        /// <param name="source">The link to the directory to synchronize.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="ignoredPaths">List of ignored files/directories.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void SyncWith(this DirectoryLink source, DirectoryLink destination, FileSystemSynchronizeMode mode, IEnumerable<string> ignoredPaths, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver,
                IgnoredPaths = ignoredPaths != null ? new HashSet<string>(ignoredPaths.Select(source.FileSystem.CorrectPathInternal)) : null
            };

            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Synchronize source file/file version with destination file.
        /// </summary>
        /// <param name="source">The link to the file/file version to synchronize.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        public static void SyncWith(this IFileResourceLink source, FileLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver
            };
            FileSystem.Transfer(source, destination, options);
        }
        /// <summary>
        /// Asynchronously synchronize source directory with destination directory.
        /// </summary>
        /// <param name="source">The link to the directory to synchronize.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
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
        /// <summary>
        /// Asynchronously synchronize source directory with destination directory.
        /// </summary>
        /// <param name="source">The link to the directory to synchronize.</param>
        /// <param name="destination">The link to the destination directory.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="ignoredPaths">List of ignored files/directories.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task SyncWithAsync(this DirectoryLink source, DirectoryLink destination, FileSystemSynchronizeMode mode, IEnumerable<string> ignoredPaths, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
            {
                FileContentComparer = comparer,
                ExceptionResolver = exceptionResolver,
                IgnoredPaths = ignoredPaths != null ? new HashSet<string>(ignoredPaths.Select(source.FileSystem.CorrectPathInternal)) : null
            };
            return FileSystem.TransferAsync(source, destination, options);
        }
        /// <summary>
        /// Asynchronously synchronize source file/file version with destination file.
        /// </summary>
        /// <param name="source">The link to the file/file version to synchronize.</param>
        /// <param name="destination">The link to the destination file.</param>
        /// <param name="mode">The synchronization mode.</param>
        /// <param name="comparer">The delegate to compare two links to files/directories.</param>
        /// <param name="exceptionResolver">The delegate to resolve exceptions.</param>
        /// <returns>The task object representing the asynchronous operation.</returns>
        public static Task SyncWithAsync(this IFileResourceLink source, FileLink destination, FileSystemSynchronizeMode mode, FileLinkContentEqualityComparer comparer = null, FileSystemExceptionResolveDelegate exceptionResolver = null)
        {
            var mode2 = mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting ? FileSystemLinkTransferMode.FullSynch : FileSystemLinkTransferMode.Synch;
            var options = new FileSystem.TransferOptions(mode2)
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
