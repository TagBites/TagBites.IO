using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Xunit;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Core;

public class UnitTestBase : IDisposable
{
    protected FileSystem DefaultFileSystem { get; }
    protected string TestDirectory { get; }

    public UnitTestBase() : this(FileSystem.Local) { }
    // Accepting the file system through the constructor (rather than a virtual property) avoids relying on derived-class state that isn't initialized yet when this constructor body runs.
    protected UnitTestBase(FileSystem fileSystem)
    {
        DefaultFileSystem = fileSystem;
        TestDirectory = string.Empty;

        var failure = string.Empty;
        try
        {
            if (DefaultFileSystem == FileSystem.Local)
            {
                TestDirectory = Path.Combine(Directory.GetCurrentDirectory(), "UnitTests", GetType().Name);
                Directory.CreateDirectory(TestDirectory);
            }
            else
            {
                // Ftp and Sftp resolve relative paths against the connection working directory, so they need a leading separator; Zip and Memory do not, and forcing it on Zip breaks top-level directory creation.
                var needsRoot = DefaultFileSystem.Kind is "ftp" or "sftp";
                TestDirectory = (needsRoot ? DefaultFileSystem.DirectorySeparatorString : string.Empty) + "test_" + GetType().Name;
            }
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
                ? GenerateName(index, memberName.Substring(0, budget - fixedLength), lineNumber)
                : Guid.NewGuid().ToString("N").Substring(0, 10);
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
            Guid.NewGuid().ToString("N").Substring(0, 8));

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
}
