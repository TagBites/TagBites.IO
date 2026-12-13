using TagBites.IO.Operations;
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
    protected static string[] GetContent(DirectoryLink directory)
    {
        return directory.FileSystem.GetDirectory(directory.FullName).GetFiles("*", true)
            .Select(x => $"{x.FullName[(directory.FullName.Length + 1)..].Replace(PathUtils.WindowsSeparator, PathUtils.DefaultSeparator)}={x.ReadAllText()}")
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
    }

    protected sealed class PassThroughOperations(FileSystem inner) : ProxyFileSystemOperations(inner);
}
