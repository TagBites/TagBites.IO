using System.Diagnostics;
using System.Runtime.CompilerServices;
using Xunit;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Core;

public class UnitTestBase : IDisposable
{
    protected FileSystem DefaultFileSystem { get; }
    protected string TestDirectory { get; }

    public UnitTestBase() : this(FileSystem.Local) { }
    // Taken through the constructor - a virtual property would run before derived state is initialized.
    protected UnitTestBase(FileSystem fileSystem)
    {
        DefaultFileSystem = fileSystem;
        TestDirectory = string.Empty;

        var failure = string.Empty;
        try
        {
            if (DefaultFileSystem == FileSystem.Local)
            {
                TestDirectory = Path.Combine(AppContext.BaseDirectory, "UnitTests", GetType().Name);
                Directory.CreateDirectory(TestDirectory);
            }
            else
                TestDirectory = DefaultFileSystem.DirectorySeparatorString + "test_" + GetType().Name;
        }
        catch (Exception ex)
        {
            failure += ex.ToString() + Environment.NewLine;
            Thread.Sleep(10);
        }

        if (DefaultFileSystem == FileSystem.Local)
            Assert.True(Directory.Exists(TestDirectory), $"UnitTestBase failed to create {TestDirectory}. {failure}");
    }

    ~UnitTestBase()
    {
        Dispose(true);
    }


    protected DirectoryLink GetDirectory(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        var path = GetTestDirectoryName(index, memberName, lineNumber);
        return DefaultFileSystem.GetDirectory(path);
    }
    protected DirectoryLink GetExistedDirectory(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        var path = GetTestDirectoryName(index, memberName, lineNumber);
        var directory = DefaultFileSystem.GetDirectory(path);
        if (!directory.Exists)
            directory.Create();

        return directory;
    }

    protected FileLink GetFile(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        var path = GetTestDirectoryName(index, memberName, lineNumber);
        var file = GetName(index, memberName, lineNumber);
        return DefaultFileSystem.GetDirectory(path).GetFile(file);
    }
    protected FileLink GetExistedFile(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        var path = GetTestDirectoryName(index, memberName, lineNumber);
        var directory = DefaultFileSystem.GetDirectory(path);
        if (!directory.Exists)
            directory.Create();

        var fileName = GetName(index, memberName, lineNumber) + ".txt";
        var file = directory.GetFile(fileName);
        file.WriteAllText("test");

        return file;
    }


    protected static string ToRelativePath(string fullName) => Path.GetRelativePath(Environment.CurrentDirectory, fullName);


    #region Generation

    protected string GetTestDirectoryName(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        return Path.Combine(TestDirectory, GetName(index, memberName, lineNumber));
    }
    protected string GetName(int? index = null, [CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0)
    {
        const int maxPathLength = 260 - 5;
        const int fileExtensionLength = 4;
        const int minMemberNameLength = 8;

        // GetExistedFile puts the generated name in the path twice - TestDirectory\<name>\<name>.txt - so both copies share the budget.
        var budget = (maxPathLength - TestDirectory.Length - fileExtensionLength - 2) / 2;
        var name = GenerateName(index, memberName, lineNumber);

        if (name.Length > budget)
        {
            var fixedLength = name.Length - memberName.Length;

            name = budget - fixedLength >= minMemberNameLength
                ? GenerateName(index, memberName[..(budget - fixedLength)], lineNumber)
                : Guid.NewGuid().ToString("N")[..10];
        }

        Debug.Assert(name.Length <= budget);

        return name;
    }
    private string GenerateName(int? index, string memberName, int lineNumber) =>
        string.Format(
            index.HasValue ? "{0}_{1}_{2}_{3}" : "{0}_{1}_{3}",
            memberName,
            lineNumber,
            index.GetValueOrDefault(),
            Guid.NewGuid().ToString("N")[..8]);

    #endregion

    #region IDisposable

    protected virtual void Dispose(bool disposing)
    {
        try
        {
            DefaultFileSystem.Dispose();

            if (DefaultFileSystem == FileSystem.Local)
                DeleteTestDirectory();
        }
        catch { /* ignored */ }
    }
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void DeleteTestDirectory()
    {
        if (!Directory.Exists(TestDirectory))
            return;

        // Tests covering read only behavior leave read only files behind, and Directory.Delete refuses to remove them.
        foreach (var path in Directory.EnumerateFiles(TestDirectory, "*", SearchOption.AllDirectories))
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        }

        Directory.Delete(TestDirectory, recursive: true);
    }

    #endregion

    public static TheoryData<string, bool, bool> CopyAndMoveWithFlag() => new()
    {
        { nameof(FileSystemExtensions.Copy), false, false },
        { nameof(FileSystemExtensions.Copy), false, true },
        { nameof(FileSystemExtensions.Copy), true, false },
        { nameof(FileSystemExtensions.Copy), true, true },
        { nameof(FileSystemExtensions.Move), false, false },
        { nameof(FileSystemExtensions.Move), false, true },
        { nameof(FileSystemExtensions.Move), true, false },
        { nameof(FileSystemExtensions.Move), true, true }
    };

    protected static Task TransferAsync(string operation, bool async, FileLink source, FileLink destination)
    {
        return (operation, async) switch
        {
            (nameof(FileSystemExtensions.Copy), true) => source.CopyAsync(destination, true),
            (nameof(FileSystemExtensions.Copy), false) => Task.Run(() => source.Copy(destination, true)),
            (nameof(FileSystemExtensions.Move), true) => source.MoveAsync(destination, true),
            (nameof(FileSystemExtensions.Move), false) => Task.Run(() => source.Move(destination, true)),
            (_, true) => source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting),
            _ => Task.Run(() => source.SyncWith(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting))
        };
    }
    protected static Task TransferAsync(string operation, bool async, DirectoryLink source, DirectoryLink destination)
    {
        return (operation, async) switch
        {
            (nameof(FileSystemExtensions.Copy), true) => source.CopyAsync(destination, true),
            (nameof(FileSystemExtensions.Copy), false) => Task.Run(() => source.Copy(destination, true)),
            (nameof(FileSystemExtensions.Move), true) => source.MoveAsync(destination, true),
            (nameof(FileSystemExtensions.Move), false) => Task.Run(() => source.Move(destination, true)),
            _ => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [])
        };
    }
    protected static Task SyncAsync(bool async, DirectoryLink source, DirectoryLink destination, FileSystemSynchronizeMode mode, string[] ignoredPaths, FileSystemExceptionResolveDelegate? exceptionResolver = null, FileLinkContentEqualityComparer? comparer = null)
    {
        return async
            ? source.SyncWithAsync(destination, mode, ignoredPaths, comparer, exceptionResolver)
            : Task.Run(() => source.SyncWith(destination, mode, ignoredPaths, comparer, exceptionResolver));
    }

    protected static DirectoryLink Mount(DirectoryLink directory) => Mount(("mounted", directory)).GetDirectory("mounted");
    protected static DirectoryLink Mount(params (string Name, FileSystemStructureLink Link)[] entries)
    {
        var directory = new VirtualDirectory();
        foreach (var (name, link) in entries)
            directory.Entries.Add(link is FileLink file ? new VirtualDirectoryEntry(file, name) : new VirtualDirectoryEntry((DirectoryLink)link, name));

        return directory.ToDirectory();
    }
}
