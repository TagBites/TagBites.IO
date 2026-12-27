using TagBites.IO.Operations;
using TagBites.IO.Tests.FileSystems;
using TagBites.Utils;
using Xunit;

namespace TagBites.IO.Tests.Core;

public abstract class TransferTestBase(FileSystem fileSystem) : UnitTestBase(fileSystem)
{
    protected static readonly TimeSpan s_hangTimeout = TimeSpan.FromSeconds(20);


    public static TheoryData<string, bool> Operations() => new()
    {
        { nameof(FileSystemExtensions.Copy), false },
        { nameof(FileSystemExtensions.Copy), true },
        { nameof(FileSystemExtensions.Move), false },
        { nameof(FileSystemExtensions.Move), true },
        { nameof(FileSystemExtensions.SyncWith), false },
        { nameof(FileSystemExtensions.SyncWith), true }
    };
    public static TheoryData<string, bool> CopyAndMove() => new()
    {
        { nameof(FileSystemExtensions.Copy), false },
        { nameof(FileSystemExtensions.Copy), true },
        { nameof(FileSystemExtensions.Move), false },
        { nameof(FileSystemExtensions.Move), true }
    };

    protected static Task MergeAsync(string operation, bool async, DirectoryLink source, DirectoryLink destination)
    {
        return (operation, async) switch
        {
            (nameof(FileSystemExtensions.Copy), true) => source.CopyAsync(destination, Resolve),
            (nameof(FileSystemExtensions.Copy), false) => Task.Run(() => source.Copy(destination, Resolve)),
            (nameof(FileSystemExtensions.Move), true) => source.MoveAsync(destination, Resolve),
            (nameof(FileSystemExtensions.Move), false) => Task.Run(() => source.Move(destination, Resolve)),
            _ => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, [])
        };

        static FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to)
        {
            return from is DirectoryLink
                ? FileSystemConflictResolveMode.MergeDirectories
                : FileSystemConflictResolveMode.Overwrite;
        }
    }
    protected static async Task CheckNestedAsync(string operation, bool async, DirectoryLink outer, DirectoryLink inner)
    {
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, inner, outer).WaitAsync(s_hangTimeout));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, outer, inner).WaitAsync(s_hangTimeout));
        Assert.Equal("summary", inner.GetFile("summary.txt").ReadAllText());
    }

    protected static DirectoryLink CreateDirectory(string fullName, params (string Name, string Content)[] files)
    {
        var directory = MemoryFileSystem.CreateMemory().GetDirectory(fullName);
        directory.Create();

        foreach (var (name, content) in files)
            directory.GetFile(name).WriteAllText(content);

        return directory;
    }
    protected static (DirectoryLink First, DirectoryLink Second, DirectoryLink Storage) OpenTwice(bool isFlat, string fullName, params (string Name, string Content)[] files)
    {
        var storage = isFlat ? new FileSystem(new PrefixFileSystemOperations()) : MemoryFileSystem.CreateMemory();
        foreach (var (name, content) in files)
            storage.GetFile($"{fullName}/{name}").WriteAllText(content);

        return (Open(storage).GetDirectory(fullName), Open(storage).GetDirectory(fullName), storage.GetDirectory(fullName));
    }
    protected static FileSystem Open(FileSystem storage, Action<string, string>? called = null) => new(new PassThroughOperations(storage) { Called = called });
    protected static string[] GetContent(DirectoryLink directory)
    {
        return directory.FileSystem.GetDirectory(directory.FullName).GetFiles("*", true)
            .Select(x => $"{x.FullName[(directory.FullName.Length + 1)..].Replace(PathUtils.WindowsSeparator, PathUtils.DefaultSeparator)}={x.ReadAllText()}")
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
    }

    protected sealed class PassThroughOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
    {
        public Action<string, string>? Called { get; init; }


        public override IFileSystemStructureLinkInfo? GetLinkInfo(string fullName) => Call(nameof(GetLinkInfo), fullName, () => base.GetLinkInfo(fullName));
        public override Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => CallAsync(nameof(GetLinkInfo), fullName, () => base.GetLinkInfoAsync(fullName));
        public override IList<IFileSystemStructureLinkInfo> GetLinks(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            return Call(nameof(GetLinks), directory.FullName, () => base.GetLinks(directory, options));
        }
        public override Task<IList<IFileSystemStructureLinkInfo>> GetLinksAsync(DirectoryLink directory, FileSystem.ListingOptions options)
        {
            return CallAsync(nameof(GetLinks), directory.FullName, () => base.GetLinksAsync(directory, options));
        }
        public override IFileLinkInfo WriteFile(FileLink file, Stream stream, bool overwrite) => Call(nameof(WriteFile), file.FullName, () => base.WriteFile(file, stream, overwrite));
        public override Task<IFileLinkInfo> WriteFileAsync(FileLink file, Stream stream, bool overwrite)
        {
            return CallAsync(nameof(WriteFile), file.FullName, () => base.WriteFileAsync(file, stream, overwrite));
        }
        public override void DeleteFile(FileLink file) => Call(nameof(DeleteFile), file.FullName, () =>
        {
            base.DeleteFile(file);
            return true;
        });
        public override Task DeleteFileAsync(FileLink file) => CallAsync(nameof(DeleteFile), file.FullName, async () =>
        {
            await base.DeleteFileAsync(file);
            return true;
        });

        private T Call<T>(string name, string fullName, Func<T> request)
        {
            Called?.Invoke(name, fullName);
            var result = request();
            Called?.Invoke(name, fullName);
            return result;
        }
        private async Task<T> CallAsync<T>(string name, string fullName, Func<Task<T>> request)
        {
            Called?.Invoke(name, fullName);
            var result = await request();
            Called?.Invoke(name, fullName);
            return result;
        }
    }
}
