using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Providers;

[Trait("Provider", "Local")]
public class LocalFileLinkTests : FileLinkTests
{
    [Fact]
    public async Task GetFileAsync_RelativePath_HasTheSameFullNameAsGetFileAsync()
    {
        var name = ToRelativePath(GetExistedFile().FullName);

        Assert.Equal(DefaultFileSystem.GetFile(name).FullName, (await DefaultFileSystem.GetFileAsync(name)).FullName);
    }

    [Fact]
    public void NameWithoutExtension_DataStream_ComesFromTheName()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        File.WriteAllText(Path.Combine(directory.FullName, "notes.txt:hidden"), "hidden");

        var file = (FileLink)directory.GetExistingLink("notes.txt:hidden")!;

        Assert.Equal("hidden", file.Name);
        Assert.Equal("hidden", file.NameWithoutExtension);
        Assert.Null(file.Extension);
    }

    [Fact]
    public void Write_NotExistsLocalDisc_ThrowException()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var file = FileSystem.Local.GetFile("Y://test.txt");
        using var ms = new MemoryStream([]);

        Assert.Throws<DirectoryNotFoundException>(() => file.Write(ms));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteOfOpenFile_ReplacesItOnlyWhenItCanBeDeletedAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("summary.txt").WriteAllText("summary");
        directory.GetFile("report.txt").WriteAllText("report");

        using (File.Open(directory.GetFile("report.txt").FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
            await Assert.ThrowsAsync<IOException>(() => MoveAsync(async, directory.GetFile("summary.txt"), directory.GetFile("report.txt")));
        Assert.Equal(["report.txt=report", "summary.txt=summary"], Directory.GetFiles(directory.FullName).Select(x => Path.GetFileName(x) + "=" + File.ReadAllText(x)).Order());

        using (File.Open(directory.GetFile("report.txt").FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            await MoveAsync(async, directory.GetFile("summary.txt"), directory.GetFile("report.txt"));
        Assert.Equal(["report.txt=summary"], Directory.GetFiles(directory.FullName).Select(x => Path.GetFileName(x) + "=" + File.ReadAllText(x)).Order());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteOfFileMadeReadOnlyLater_ReplacesItAsync(bool async)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("planner.new");
        source.WriteAllText("new");
        var destination = directory.GetFile("planner.dat");
        destination.WriteAllText("old");
        Assert.False(destination.IsReadOnly);
        File.SetAttributes(destination.FullName, FileAttributes.ReadOnly);

        if (async)
            await source.MoveAsync(destination, true);
        else
            source.Move(destination, true);

        Assert.Equal("new", File.ReadAllText(Assert.Single(Directory.GetFiles(directory.FullName))));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Move_OverwriteOfLoadedLibrary_ChangesNothingAsync(bool onlyExecutable, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("planner.new");
        source.WriteAllText("new");
        var destination = directory.GetFile("planner.dll");
        File.Copy(typeof(FileSystem).Assembly.Location, destination.FullName);
        var length = new FileInfo(destination.FullName).Length;
        if (onlyExecutable)
        {
            var security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ReadAndExecute, AccessControlType.Allow));
            new FileInfo(destination.FullName).SetAccessControl(security);
        }

        var library = NativeLibrary.Load(destination.FullName);
        try
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
            {
                if (async)
                    await source.MoveAsync(destination, true);
                else
                    source.Move(destination, true);
            });

            Assert.Equal(["planner.dll", "planner.new"], Directory.GetFiles(directory.FullName).Select(Path.GetFileName).Order());
            Assert.Equal(length, new FileInfo(destination.FullName).Length);
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteOfLoadedReadOnlyLibrary_KeepsItsAttributesAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("planner.new");
        source.WriteAllText("new");
        var destination = directory.GetFile("planner.dll");
        File.Copy(typeof(FileSystem).Assembly.Location, destination.FullName);
        Assert.False(destination.IsReadOnly);
        var attributes = FileAttributes.ReadOnly | FileAttributes.Hidden;
        File.SetAttributes(destination.FullName, attributes);

        var library = NativeLibrary.Load(destination.FullName);
        try
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => MoveAsync(async, source, destination));

            Assert.Equal(["planner.dll", "planner.new"], Directory.GetFiles(directory.FullName).Select(Path.GetFileName).Order());
            Assert.Equal(attributes, File.GetAttributes(destination.FullName) & attributes);
            Assert.Equal("new", File.ReadAllText(source.FullName));
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteOfAnotherHardLink_LeavesOnlyTheDestinationAsync(bool async)
    {
        if (OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("daily.1.txt");
        source.WriteAllText("notes");
        var destination = directory.GetFile("daily.0.txt");
        Assert.Equal(0, CreateHardLink(source.FullName, destination.FullName));
        Assert.False(source.IsReadOnly || destination.IsReadOnly);
        File.SetUnixFileMode(source.FullName, UnixFileMode.UserRead);

        await MoveAsync(async, source, destination);

        var fileName = Assert.Single(Directory.GetFiles(directory.FullName));
        Assert.Equal(destination.FullName, fileName);
        Assert.Equal("notes", File.ReadAllText(fileName));
        Assert.Equal(UnixFileMode.UserRead, File.GetUnixFileMode(fileName));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteOfFileWithTheSameLengthAndTime_ReplacesTheContentAsync(bool async)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("january.new");
        var destination = directory.GetFile("january.txt");
        var time = new DateTime(2026, 1, 31, 12, 0, 0, DateTimeKind.Utc);

        foreach (var (file, content) in new[] { (source, "changed"), (destination, "initial") })
        {
            File.WriteAllText(file.FullName, content);
            File.SetLastWriteTimeUtc(file.FullName, time);
        }

        await MoveAsync(async, source, destination);

        var fileName = Assert.Single(Directory.GetFiles(directory.FullName));
        Assert.Equal(destination.FullName, fileName);
        Assert.Equal("changed", File.ReadAllText(fileName));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteThroughLinkedDirectory_KeepsTheFileAsync(bool async)
    {
        if (OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var destination = directory.GetFile("reports/notes.txt");
        destination.WriteAllText("notes");
        Directory.CreateSymbolicLink(Path.Combine(directory.FullName, "current"), Path.Combine(directory.FullName, "reports"));

        await MoveAsync(async, directory.GetFile("current/notes.txt"), destination);

        Assert.Equal("notes", File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(directory.FullName, "reports")))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteBySourceThatCannotBeRemoved_ChangesNothingAsync(bool async)
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var source = directory.GetFile("incoming/report.txt");
        source.WriteAllText("new");
        var destination = directory.GetFile("report.txt");
        destination.WriteAllText("old");
        var sourceDirectoryName = Path.Combine(directory.FullName, "incoming");
        File.SetUnixFileMode(sourceDirectoryName, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        try
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => MoveAsync(async, source, destination));
        }
        finally
        {
            File.SetUnixFileMode(sourceDirectoryName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        Assert.Equal("old", File.ReadAllText(Assert.Single(Directory.GetFiles(directory.FullName))));
        Assert.Equal("new", File.ReadAllText(source.FullName));
    }

    [DllImport("libc", EntryPoint = "link")]
    private static extern int CreateHardLink(string existingFileName, string fileName);
    private static Task MoveAsync(bool async, FileLink source, FileLink destination) => async ? source.MoveAsync(destination, true) : Task.Run(() => source.Move(destination, true));
}

[Trait("Provider", "Local")]
public class LocalDirectoryLinkTests : DirectoryLinkTests
{
    protected override bool HasRoot => !OperatingSystem.IsWindows();


    protected override string GetNameRelativeToWorkingDirectory([CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0) => ToRelativePath(GetExistedDirectory(null, memberName, lineNumber).FullName);

    [Fact]
    public async Task GetDirectoryAsync_RelativePath_HasTheSameFullNameAsGetDirectoryAsync()
    {
        var name = ToRelativePath(GetExistedDirectory().FullName);

        Assert.Equal(DefaultFileSystem.GetDirectory(name).FullName, (await DefaultFileSystem.GetDirectoryAsync(name)).FullName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ContentPath_RelativePath_IsTheFullPathAsync(bool async)
    {
        var directory = DefaultFileSystem.GetDirectory(ToRelativePath(GetExistedDirectory(async ? 1 : 0).FullName));
        var file = directory.GetFile("notes.txt");

        if (async)
            await file.WriteAllTextAsync("notes");
        else
            file.WriteAllText("notes");

        var fullName = Path.GetFullPath(file.FullName);
        var listed = Assert.Single(async ? await directory.GetFilesAsync() : directory.GetFiles());

        Assert.Equal(fullName, file.ContentPath);
        Assert.Equal(fullName, listed.ContentPath);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLinks_MountedRelativeLocalDirectory_ReturnsFullNamesAsync(bool async)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("2026/january.txt").WriteAllText("january");
        var mounted = Mount(FileSystem.Local.GetDirectory(ToRelativePath(directory.FullName)));

        var links = async ? await mounted.GetLinksAsync("*", true) : mounted.GetLinks("*", true);

        Assert.Equal(["/mounted/2026", "/mounted/2026/january.txt"], links.Select(x => x.FullName).Order(StringComparer.Ordinal));
        Assert.Equal("january", links.OfType<FileLink>().Single().ReadAllText());
    }

    [Theory]
    [InlineData(".\\")]
    [InlineData("..\\")]
    public void DriveRelativePath_IsWritable(string prefix)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        var currentDirectory = prefix == ".\\" ? Environment.CurrentDirectory : Path.GetDirectoryName(Environment.CurrentDirectory)!;
        var name = Environment.CurrentDirectory[..2] + prefix + Path.GetRelativePath(currentDirectory, directory.FullName);

        DefaultFileSystem.GetFile(name + "\\summary.txt").WriteAllText("summary");
        DefaultFileSystem.GetDirectory(name).GetDirectory("2026").Create();

        Assert.Equal("summary", directory.GetFile("summary.txt").ReadAllText());
        Assert.True(directory.GetDirectory("2026").Exists);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PathRelativeToTheDrive_EveryOperation_KeepsTheRequestedNameAsync(bool rooted, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var fullName = GetExistedDirectory(async ? 1 : 0).FullName;
        var name = rooted ? fullName[2..] : Environment.CurrentDirectory[..2] + ToRelativePath(fullName);
        var directory = DefaultFileSystem.GetDirectory(name);
        var notes = directory.GetFile("2026/notes.txt");
        var summary = directory.GetFile("2026/summary.txt");
        var archive = directory.GetDirectory("archive");
        var hidden = new FileSystemLinkMetadata { IsHidden = true };

        if (async)
        {
            await notes.WriteAllTextAsync("notes");
            await notes.MoveAsync(summary);
            await summary.Parent!.MoveAsync(archive);
            await archive.UpdateMetadataAsync(hidden);
        }
        else
        {
            notes.WriteAllText("notes");
            notes.Move(summary);
            summary.Parent!.Move(archive);
            archive.UpdateMetadata(hidden);
        }

        var links = async ? await directory.GetLinksAsync("*", true) : directory.GetLinks("*", true);
        Assert.Equal([name + @"\archive", name + @"\archive\summary.txt"], links.Select(x => x.FullName).Order());
        Assert.True(archive.IsHidden);
        Assert.Equal("notes", File.ReadAllText(Path.Combine(fullName, "archive", "summary.txt")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Delete_ContainsFileInUse_ThrowIOException(bool recursive)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var file = GetExistedFile();
        var directory = file.Parent!;

        using (file.OpenRead())
            Assert.Throws<IOException>(() => directory.Delete(recursive));

        Assert.True(directory.Exists);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteAsync_ContainsFileInUse_ThrowIOException(bool recursive)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var file = GetExistedFile();
        var directory = file.Parent!;

        await using (await file.OpenAsync(FileAccess.Read))
            await Assert.ThrowsAsync<IOException>(() => directory.DeleteAsync(recursive));

        Assert.True(directory.Exists);
    }

    [Fact]
    public void GetFiles_PatternOfAnotherDirectory_ThrowsInvalidOperationException()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        directory.GetFile("summary.txt").WriteAllText("summary");
        var child = directory.GetDirectory("2026");
        child.GetFile("january.txt").WriteAllText("january");

        Assert.Throws<InvalidOperationException>(() => child.GetFiles("..\\*.txt"));
        Assert.Equal("january.txt", Assert.Single(child.GetFiles("*.txt")).Name);
    }

    [Theory]
    [InlineData(".", false)]
    [InlineData(".", true)]
    [InlineData(" ", false)]
    [InlineData(" ", true)]
    public async Task NameThatWindowsChanges_EveryChange_KeepsTheOtherFileAsync(string suffix, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("notes").WriteAllText("notes");
        directory.GetFile("reports/summary.txt").WriteAllText("summary");
        var readOnly = new FileSystemLinkMetadata { IsReadOnly = true };
        var memory = MemoryFileSystem.CreateMemory();

        var file = directory.GetFile("notes" + suffix);
        var child = directory.GetDirectory("reports" + suffix);
        Func<Task>[] changes = async
            ? [file.DeleteAsync, () => file.MoveAsync(directory.GetFile("moved")), () => file.MoveAsync(memory.GetFile("/notes")), () => file.UpdateMetadataAsync(readOnly), () => child.DeleteAsync(true), () => child.MoveAsync(directory.GetDirectory("moved"))]
            : [() => Run(file.Delete), () => Run(() => file.Move(directory.GetFile("moved"))), () => Run(() => file.Move(memory.GetFile("/notes"))), () => Run(() => file.UpdateMetadata(readOnly)), () => Run(() => child.Delete(true)), () => Run(() => child.Move(directory.GetDirectory("moved")))];

        foreach (var change in changes)
            await Assert.ThrowsAsync<IOException>(change);

        Assert.Equal("notes", directory.GetFile("notes").ReadAllText());
        Assert.False(directory.GetFile("notes").IsReadOnly);
        Assert.Equal(["notes", "reports", "summary.txt"], directory.GetLinks(recursive: true).Select(x => x.Name).Order());

        static Task Run(Action action) => Task.Run(action);
    }

    [Theory]
    [InlineData("reports.", false)]
    [InlineData("reports.", true)]
    [InlineData("reports ", false)]
    [InlineData("reports ", true)]
    [InlineData("NUL", false)]
    [InlineData("NUL", true)]
    public async Task Create_NameThatWindowsChanges_CreatesNothingAsync(string name, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        var child = directory.GetDirectory(name);
        var file = child.GetFile("summary.txt");

        if (async)
        {
            await Assert.ThrowsAsync<IOException>(() => child.CreateAsync());
            await Assert.ThrowsAsync<IOException>(() => file.WriteAllTextAsync("summary"));
        }
        else
        {
            Assert.Throws<IOException>(() => child.Create());
            Assert.Throws<IOException>(() => file.WriteAllText("summary"));
        }

        Assert.Empty(directory.GetLinks());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task NameThatOnlyWindowsChanges_OtherHost_IsKeptAsync(bool mounted, bool async)
    {
        if (OperatingSystem.IsWindows())
            return;

        string[] names = ["NUL", "draft:", "notes.", "reports ", "summary:1.txt", "what?.txt"];
        var storage = GetExistedDirectory(async ? 1 : 0);
        var directory = mounted ? Mount(storage) : storage;

        foreach (var name in names)
        {
            var file = directory.GetDirectory(name).GetFile("january.txt");

            if (async)
            {
                await file.WriteAllTextAsync(name);
                file = (FileLink)await file.RenameAsync(name);
            }
            else
            {
                file.WriteAllText(name);
                file = (FileLink)file.Rename(name);
            }

            Assert.Equal(name, file.Name);
            Assert.Equal(name, file.Parent!.Name);
            Assert.Equal(name, file.ReadAllText());
        }

        Assert.Equal(
            names.Select(x => $"{x}/{x}"),
            Directory.GetFiles(storage.FullName, "*", SearchOption.AllDirectories).Select(x => Path.GetRelativePath(storage.FullName, x)).Order(StringComparer.Ordinal));
        Assert.Equal(names, directory.GetFiles("*", true).Select(x => x.Name).Order(StringComparer.Ordinal));

        directory.GetDirectory("notes.").Delete(true);
        directory.GetDirectory("reports ").Delete(true);
        Assert.Equal(4, directory.GetDirectories().Count);
    }

    [Theory]
    [InlineData("reports ")]
    [InlineData("reports...")]
    public void NameThatWindowsKeeps_ExistingDirectory_IsWritable(string name)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        Directory.CreateDirectory(Path.Combine(directory.FullName, name, "2026"));
        File.WriteAllText(Path.Combine(directory.FullName, name, "summary.txt"), "summary");
        var mounted = Mount(directory);

        foreach (var root in new[] { directory, mounted })
        {
            var file = Assert.Single(root.GetFiles("*", true), x => x.Name == "summary.txt");
            file.WriteAllText("changed");
            Assert.Equal("changed", root.GetFile(name + "/summary.txt").ReadAllText());

            root.GetFile(name + "/2026/january.txt").WriteAllText("january");
            Assert.Equal("january", root.GetFile(name + "/2026/january.txt").ReadAllText());
        }

        directory.GetDirectory("archive").Create();
        Assert.Throws<IOException>(() => directory.GetFile("archive /summary.txt").WriteAllText("summary"));
        Assert.Empty(directory.GetDirectory("archive").GetLinks());
    }

    [Fact]
    public void DirectoryNameThatWindowsChanges_Mounted_IsReadable()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        directory.GetFile("Harbor Supply Inc/invoices/january.txt").WriteAllText("january");
        var invoices = directory.GetDirectory("Harbor Supply Inc./invoices");

        var mounted = Mount(invoices);

        Assert.Equal("january", mounted.GetFile("january.txt").ReadAllText());
        Assert.NotNull(mounted.GetExistingLink("january.txt"));
        Assert.False(mounted.GetFile("january.txt.").Exists);
    }

    [Fact]
    public void NameThatWindowsChanges_MountedDevicePath_IsNotAnotherFile()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = DefaultFileSystem.GetDirectory(@"\\.\" + GetExistedDirectory().FullName);
        directory.GetFile("notes").WriteAllText("notes");
        directory.GetFile("archive/january.txt").WriteAllText("january");
        var mounted = Mount(directory);

        Assert.False(mounted.GetFile("notes.").Exists);
        Assert.Throws<IOException>(() => mounted.GetFile("notes.").WriteAllText("other"));
        Assert.Throws<IOException>(() => directory.GetFile("notes.").WriteAllText("other"));
        Assert.Throws<IOException>(() => directory.GetFile("archive /january.txt").WriteAllText("other"));
        Assert.Equal("notes", mounted.GetFile("notes").ReadAllText());
        Assert.Equal("january", mounted.GetFile("archive/january.txt").ReadAllText());
    }

    [Fact]
    public void NameThatWindowsChanges_MountedWithoutNormalization_IsReadable()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = DefaultFileSystem.GetDirectory(@"\\?\" + GetExistedDirectory().FullName);
        var mounted = Mount(directory);
        File.WriteAllText(directory.FullName + @"\notes.", "with a dot");
        File.WriteAllText(directory.FullName + @"\notes", "without a dot");

        Assert.Equal("with a dot", mounted.GetFile("notes.").ReadAllText());

        mounted.GetFile("notes.").Delete();
        Assert.Equal("notes", Assert.Single(directory.GetLinks()).Name);
    }

    [Theory]
    [InlineData("/mounted/...")]
    [InlineData("/mounted/.. ")]
    [InlineData("/mounted/ ")]
    public void Delete_AnotherSpellingOfTheMountedDirectory_KeepsIt(string fullName)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("notes.txt").WriteAllText("notes");

        Record.Exception(() => Mount(directory).FileSystem.GetDirectory(fullName).Delete(true));

        Assert.Equal("notes", directory.GetFile("notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData("/MOUNTED/Docs/notes.txt", "/mounted", "Docs/notes.txt", true)]
    [InlineData("/mounted/Docs/notes.txt", "/mounted/docs", "notes.txt", false)]
    public void GetRelativeNameTo_LetterCase_FollowsTheMountedStorage(string fullName, string parentFullName, string expected, bool caseSensitiveResult)
    {
        var localRoot = Mount(FileSystem.Local.GetDirectory(AppContext.BaseDirectory));

        Assert.Equal(caseSensitiveResult || OperatingSystem.IsWindows() ? expected : null, GetRelativeName(localRoot));

        string? GetRelativeName(DirectoryLink root) => root.FileSystem.GetFile(fullName).GetRelativeNameTo(root.FileSystem.GetDirectory(parentFullName));
    }

    [Theory]
    [InlineData("mounted/.. /notes.txt")]
    public void ParentSegment_MountedLocalDirectory_StaysInsideTheMount(string fullName)
    {
        var parent = GetExistedDirectory();
        parent.GetFile("notes.txt").WriteAllText("outside");
        parent.GetDirectory("inside/docs").Create();

        var root = Mount(parent.GetDirectory("inside")).Parent!;
        var directoryName = fullName.Remove(fullName.Length - "/notes.txt".Length);

        Assert.False(root.GetFile(fullName).Exists);
        Assert.Null(root.GetExistingLink(fullName));
        Assert.Null(root.FileSystem.GetExisting(fullName));
        Assert.DoesNotContain(root.GetDirectory(directoryName).GetLinks(), x => x.Name == "notes.txt");

        Record.Exception(() => root.GetFile(fullName).WriteAllText("changed"));
        Record.Exception(() => root.GetDirectory(directoryName).Delete(true));
        Assert.Equal("outside", parent.GetFile("notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData("mounted/notes.txt:hidden")]
    [InlineData("mounted/notes.txt::$DATA")]
    public void ColonInName_MountedLocalDirectory_ReachesNoDataStream(string fullName)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var parent = GetExistedDirectory();
        parent.GetFile("notes.txt").WriteAllText("content");
        File.WriteAllText(Path.Combine(parent.FullName, "notes.txt:hidden"), "hidden");

        var file = Mount(parent).Parent!.GetFile(fullName);

        Assert.ThrowsAny<Exception>(() => file.ReadAllText());
        Assert.ThrowsAny<Exception>(() => file.WriteAllText("changed"));
        Assert.Equal("content", parent.GetFile("notes.txt").ReadAllText());
        Assert.Equal("hidden", File.ReadAllText(Path.Combine(parent.FullName, "notes.txt:hidden")));
        Assert.Equal("hidden", ((FileLink)parent.GetExistingLink("notes.txt:hidden")!).ReadAllText());
    }

    [Theory]
    [InlineData("a:b")]
    [InlineData("notes.txt:hidden")]
    [InlineData("C:")]
    [InlineData("reports|2026")]
    [InlineData("a:b/notes.txt")]
    public async Task Exists_NameTheMountedFileSystemRejects_IsFalseAsync(string name)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var root = Mount(FileSystem.Local.GetDirectory(AppContext.BaseDirectory)).Parent!;
        var fullName = "/mounted/" + name;

        Assert.False(root.GetFile(fullName).Exists);
        Assert.False(root.GetDirectory(fullName).Exists);
        Assert.Null(root.FileSystem.GetExisting(fullName));
        Assert.Null(await root.FileSystem.GetExistingAsync(fullName));
        Assert.ThrowsAny<Exception>(() => root.GetFile(fullName).WriteAllText("content"));
        Assert.ThrowsAny<Exception>(() => root.GetDirectory(fullName).Create());
    }

    [Fact]
    public void Move_LocalDeviceName_ThrowsAndKeepsTheSource()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory();
        var file = directory.GetFile("notes.txt");
        file.WriteAllText("content");
        var memoryFile = MemoryFileSystem.CreateMemory().GetFile("/notes.txt");
        memoryFile.WriteAllText("content");

        Assert.ThrowsAny<Exception>(() => file.Rename("NUL"));
        Assert.ThrowsAny<Exception>(() => memoryFile.Move(directory.GetFile("NUL")));
        Assert.ThrowsAny<Exception>(() => directory.GetFile("NUL").OpenWrite());
        Assert.ThrowsAny<Exception>(() => directory.GetFile("NUL").OpenReadWrite());

        Assert.Equal("content", directory.GetFile("notes.txt").ReadAllText());
        Assert.Equal("content", memoryFile.ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Rename_BackslashInName_ThrowsAndKeepsTheFileAsync(bool async)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetDirectory("archive").Create();
        var file = directory.GetFile("notes.txt");
        file.WriteAllText("notes");

        await Assert.ThrowsAsync<ArgumentException>(() => async
            ? file.RenameAsync(@"archive\notes.txt")
            : Task.Run(() => file.Rename(@"archive\notes.txt")));

        Assert.Equal("notes", File.ReadAllText(Assert.Single(Directory.GetFiles(directory.FullName))));
    }
}

[Trait("Provider", "Local")]
public class LocalFileSystemStructureLinkTests : FileSystemStructureLinkTests
{
    // Local denies FILE_WRITE_ATTRIBUTES on directory handles in this environment.
    protected override bool SupportsDirectoryLastWriteTime => false;
    // Windows does not treat the read-only attribute on a directory as a write restriction, so Local always reports false.
    protected override bool SupportsDirectoryReadOnlyAttribute => false;
    // Local wraps System.IO.FileSystemWatcher, which needs the path to exist.
    protected override bool SupportsWatcherOnMissingLink => false;
}

[Trait("Provider", "Local")]
[Trait("Category", nameof(FileSystemLinkSynchronizer))]
public class LocalFileSystemLinkSynchronizerTests() : UnitTestBase(FileSystem.Local)
{
    [Fact]
    public async Task Enabled_ChangeInSubdirectory_PropagatesToDestinationAsync()
    {
        var source = GetExistedDirectory();
        source.GetFile("2026/january.txt").WriteAllText("january");
        var destination = GetExistedDirectory(1);
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitForContentAsync(destination.GetFile("2026/january.txt"), "january");

        await Task.Delay(1000);
        File.WriteAllText(source.GetFile("2026/january.txt").FullName, "january, corrected");

        await WaitForContentAsync(destination.GetFile("2026/january.txt"), "january, corrected");
    }

    [Fact]
    public async Task Enabled_FileSource_PropagatesEachChangeAsync()
    {
        var source = GetExistedDirectory().GetFile("prices.txt");
        source.WriteAllText("1");
        var destination = GetExistedDirectory(1);
        using var synchronizer = new FileSystemLinkSynchronizer();
        synchronizer.Add(source, destination, FileSystemSynchronizeMode.OneWay);
        synchronizer.Enabled = true;
        await WaitForContentAsync(destination.GetFile("prices.txt"), "1");

        for (var i = 2; i < 5; i++)
        {
            await Task.Delay(500);
            File.WriteAllText(source.FullName, $"{i}");
            await WaitForContentAsync(destination.GetFile("prices.txt"), $"{i}");
        }
    }

    private static async Task WaitForContentAsync(FileLink file, string content)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline && TryRead(file.FullName) != content)
            await Task.Delay(50);

        Assert.Equal(content, TryRead(file.FullName));
    }
    private static string? TryRead(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            // The synchronizer opens the file without sharing while it writes.
            return null;
        }
    }
}

[Trait("Provider", "Local")]
[Trait("Category", nameof(FileSystemExtensions))]
public class LocalTransferTests() : TransferTestBase(FileSystem.Local)
{
    [Theory]
    [MemberData(nameof(Operations))]
    public async Task NestedDirectoryInAnotherSpelling_ThrowsIOExceptionAsync(string operation, bool async)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("reports/2026/summary.txt").WriteAllText("summary");
        await CheckNestedAsync(operation, async, FileSystem.Local.GetDirectory(System.IO.Path.Combine(directory.FullName, "archive", "..", "reports")), directory.GetDirectory("reports/2026"));
        Assert.Equal(["reports/2026/summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SiblingNamedWithParentSegment_IsTransferredAsync(string operation, bool async)
    {
        var parent = GetExistedDirectory();
        parent.GetFile("reports/summary.txt").WriteAllText("summary");

        await TransferAsync(operation, async, parent.GetDirectory("reports"), parent.GetDirectory("reports/../archive"));

        Assert.Equal("summary", parent.GetFile("archive/summary.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceEndsBeforeItsLength_KeepsTheSourceAsync(string operation, bool async)
    {
        var directory = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var source = new FileSystem(new DeclaredLengthOperations(directory.FileSystem) { ReadableLength = 2, DeclaredLength = 7 }).GetFile("/incoming/summary.txt");

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, GetExistedDirectory().GetFile("summary.txt")));

        Assert.Equal(["summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CopyTo_SourceEndsWithParentSegment_UsesTheDirectoryNameAsync(bool async)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("reports/2026/january.txt").WriteAllText("january");
        var source = FileSystem.Local.GetDirectory(System.IO.Path.Combine(directory.FullName, "reports", "2026", ".."));
        var destination = directory.GetDirectory("archive");

        var copy = async ? await source.CopyToAsync(destination) : source.CopyTo(destination);

        Assert.Equal("reports", copy.Name);
        Assert.Equal(["2026/january.txt=january"], GetContent(destination.GetDirectory("reports")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_IgnoredPathOfMountedLocalDirectory_IgnoresLetterCaseAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/incoming", ("Config.json", "new"), ("Data/january.txt", "january"));
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("config.json").WriteAllText("old");
        directory.GetFile("data/notes.txt").WriteAllText("notes");

        await SyncAsync(async, source, Mount(directory), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/mounted/config.json", "/mounted/data/notes.txt"]);

        Assert.Equal(["config.json=old", "data/january.txt=january", "data/notes.txt=notes"], GetContent(directory));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SyncWith_IgnoredLocalPathInAnotherSpelling_IsKeptAsync(bool async, bool relativeDestination)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("keep/notes.txt").WriteAllText("notes");
        directory.GetFile("stale/notes.txt").WriteAllText("stale");
        var relativeName = ToRelativePath(directory.FullName);
        var destination = relativeDestination ? FileSystem.Local.GetDirectory(relativeName) : directory;
        var ignoredName = System.IO.Path.Combine(relativeDestination ? directory.FullName : relativeName, "keep");

        await SyncAsync(async, CreateDirectory("/reports", ("summary.txt", "summary")), destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [ignoredName]);

        Assert.Equal(["keep/notes.txt=notes", "summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_IgnoredLocalPathInAnotherLetterCase_IsKeptAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("config.json").WriteAllText("settings");
        directory.GetFile("archive/notes.txt").WriteAllText("notes");

        await SyncAsync(async, source, directory, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [directory.GetFile("Config.json").FullName, directory.GetFile("ARCHIVE/Notes.txt").FullName]);

        Assert.Equal(["archive/notes.txt=notes", "config.json=settings", "summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_EmptyIgnoredPath_IgnoresNothingAsync(bool async)
    {
        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("stale.txt").WriteAllText("stale");

        await SyncAsync(async, CreateDirectory("/incoming", ("summary.txt", "summary")), directory, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [""]);

        Assert.Equal(["summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_NamesInAnotherLetterCase_LocalDestinationThrowsIOExceptionAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/incoming", ("notes.txt", "lower"), ("NOTES.txt", "upper"), ("Archive/2025.txt", "2025"));
        var directory = GetExistedDirectory(async ? 1 : 0);

        foreach (var destination in new[] { directory, Mount(directory) })
        {
            await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, []));
            Assert.Empty(GetContent(directory));
        }

        await SyncAsync(async, source, directory, FileSystemSynchronizeMode.OneWay, ["/incoming/NOTES.txt"]);
        Assert.Equal(["Archive/2025.txt=2025", "notes.txt=lower"], GetContent(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NamesInAnotherLetterCase_LocalDestination_ThrowsWithoutOverwriteAsync(bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/reports", ("notes.txt", "lower"), ("NOTES.txt", "upper"));
        var destination = GetExistedDirectory(async ? 1 : 0);

        await Assert.ThrowsAsync<IOException>(() => async
            ? source.MoveAsync(destination, FileSystemConflictResolveMode.MergeDirectories)
            : Task.Run(() => source.Move(destination, FileSystemConflictResolveMode.MergeDirectories)));

        Assert.Equal(2, GetContent(source).Length + GetContent(destination).Length);
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task NamesInAnotherLetterCase_OverwriteOfLocalDestination_KeepsTheContentAsync(string operation, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        foreach (var name in new[] { "notes.txt", "notes/january.txt" })
        {
            var source = CreateDirectory("/reports", (name, "lower"), (name.Replace("notes", "NOTES"), "upper"));
            var destination = GetExistedDirectory(async ? 1 : 0).GetDirectory(operation + Path.GetExtension(name) + name.Length);

            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, destination));

            var content = GetContent(source).Concat(GetContent(destination)).Select(x => x.Split('=')[1]).Distinct();
            Assert.Equal(["lower", "upper"], content.Order());
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task DirectoriesInAnotherLetterCase_MergedInLocalDestination_KeepTheContentAsync(string operation, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/reports", ("sales/2025/summary.txt", "lower"), ("Sales/2025/Summary.txt", "upper"));
        var destination = GetExistedDirectory(async ? 1 : 0).GetDirectory(operation);
        await Assert.ThrowsAsync<IOException>(() => MergeAsync(operation, async, source, destination));

        var content = GetContent(source).Concat(GetContent(destination)).Select(x => x.Split('=')[1]).Distinct();
        Assert.Equal(["lower", "upper"], content.Order());

        var other = CreateDirectory("/reports", ("sales/january.txt", "january"), ("Sales/february.txt", "february"));
        await MergeAsync(operation, async, other, destination.GetDirectory("2026"));
        Assert.Equal(["february", "january"], GetContent(destination.GetDirectory("2026")).Select(x => x.Split('=')[1]));
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task OtherLocalInstance_KeepsTheContentAsync(string operation, bool async)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("reports/summary.txt").WriteAllText("summary");
        var other = new FileSystem(new PassThroughOperations(FileSystem.Local)).GetDirectory(directory.FullName);

        await TransferAsync(operation, async, other.GetFile("reports/summary.txt"), directory.GetFile("reports/summary.txt"));
        await TransferAsync(operation, async, directory.GetDirectory("reports"), other.GetDirectory("reports"));

        Assert.Equal(["reports/summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    public async Task Transfer_OtherSpellingOfTheLocalPath_KeepsTheContentAsync(string operation, bool async, bool mounted)
    {
        var directory = GetExistedDirectory();
        var relativeName = ToRelativePath(directory.FullName);
        directory.GetFile("Reports/Notes.txt").WriteAllText("content");

        foreach (var name in new[] { relativeName, Path.Combine(directory.FullName, "..", directory.Name) })
        {
            var other = FileSystem.Local.GetDirectory(name);
            var (source, destination) = mounted ? (Mount(other), Mount(directory)) : (other, directory);

            await TransferAsync(operation, async, source.GetFile("Reports/Notes.txt"), destination.GetFile("Reports/Notes.txt"));
            await TransferAsync(operation, async, destination.GetDirectory("Reports"), source.GetDirectory("Reports"));
            await TransferAsync(operation, async, destination.GetFiles("*", true).Single(), destination.GetFile("Reports/Notes.txt"));

            if (mounted)
                await TransferAsync(operation, async, source.GetFiles("*", true).Single(), source.GetFile("Reports/Notes.txt"));

            Assert.Equal("content", directory.GetFile("Reports/Notes.txt").ReadAllText());
        }
    }

    [Theory]
    [InlineData("notes.", "Notes", false)]
    [InlineData("notes.", "Notes", true)]
    [InlineData("notes ", "notes", false)]
    [InlineData("notes ", "notes", true)]
    public async Task NameThatWindowsChanges_ThrowsIOExceptionAsync(string name, string existingName, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/reports", (name, "source"), ("archive/" + name + "/summary.txt", "summary"));
        var destination = GetExistedDirectory(async ? 1 : 0);
        destination.GetFile(existingName).WriteAllText("existing");
        destination.GetFile("archive/" + existingName + "/existing.txt").WriteAllText("existing");

        foreach (var target in new[] { destination, Mount(destination) })
        {
            await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, target, FileSystemSynchronizeMode.OneWay, []));
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Copy), async, source.GetDirectory("archive/" + name), target.GetDirectory("archive/" + name)));
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Copy), async, source.GetFile(name), target.GetFile(name)));
        }

        Assert.Equal("existing", destination.GetFile(existingName).ReadAllText());
        Assert.Equal("existing", destination.GetFile("archive/" + existingName + "/existing.txt").ReadAllText());
    }

    [Theory]
    [InlineData(".", false)]
    [InlineData(".", true)]
    [InlineData(" ", false)]
    [InlineData(" ", true)]
    public async Task Move_OntoNameThatWindowsChanges_KeepsBothSidesAsync(string suffix, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = GetExistedDirectory(async ? 1 : 0);
        directory.GetFile("draft.txt").WriteAllText("draft");
        directory.GetFile("notes").WriteAllText("notes");
        directory.GetFile("incoming/january.txt").WriteAllText("january");
        directory.GetFile("reports/summary.txt").WriteAllText("summary");

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, directory.GetFile("draft.txt"), directory.GetFile("notes" + suffix)));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, directory.GetDirectory("incoming"), directory.GetDirectory("reports" + suffix)));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, directory.GetDirectory("incoming"), directory.GetDirectory("archive" + suffix)));

        Assert.Equal(["draft.txt=draft", "incoming/january.txt=january", "notes=notes", "reports/summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task NameThatWindowsChanges_AsksTheExceptionResolverAsync(string operation, bool async)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var source = CreateDirectory("/incoming", ("january.txt", "january"), ("notes.", "notes"), ("NUL", "nothing"), ("summary.txt", "summary"));
        var destination = GetExistedDirectory();
        var failed = new List<string>();

        FileSystemExceptionResolveMode Skip(IFileSystemLink from, IFileSystemLink to, Exception exception, int attempt)
        {
            Assert.IsType<IOException>(exception);
            failed.Add(from.Name);
            return FileSystemExceptionResolveMode.Skip;
        }

        await ((operation, async) switch
        {
            (nameof(FileSystemExtensions.Copy), true) => source.CopyAsync(destination, true, Skip),
            (nameof(FileSystemExtensions.Copy), false) => Task.Run(() => source.Copy(destination, true, Skip)),
            (nameof(FileSystemExtensions.Move), true) => source.MoveAsync(destination, true, Skip),
            (nameof(FileSystemExtensions.Move), false) => Task.Run(() => source.Move(destination, true, Skip)),
            _ => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, [], Skip)
        });

        Assert.Equal(["NUL", "notes."], failed.Order(StringComparer.Ordinal));
        Assert.Equal(["january.txt=january", "summary.txt=summary"], GetContent(destination));
        if (operation == nameof(FileSystemExtensions.Move))
            Assert.Equal(["NUL=nothing", "notes.=notes"], GetContent(source));
    }
}

[Trait("Provider", "Local")]
[Trait("Category", nameof(FileSystem))]
public class LocalFileSystemTests
{
    [Fact]
    public void Local_ReportsItsCapabilities()
    {
        Assert.True(FileSystem.Local.SupportsWriteOperations);
        Assert.True(FileSystem.Local.SupportsSynchronousCalls);
        Assert.True(FileSystem.Local.SupportsWatcher);
    }

    [Fact]
    public void Features_Local_ReportsTheWatcher()
    {
        Assert.True(FileSystem.Local.Features.HasFlag(FileSystemFeatures.Watcher));
    }

    [Fact]
    public void Kind_Local_IsTheWellKnownValue()
    {
        Assert.Equal(KnowFileSystemKind.Local, FileSystem.Local.Kind);
    }

    // Drive letters, UNC shares and the backslash separator exist only on Windows, so these run there.
    [Theory]
    [InlineData("C:\\")]
    [InlineData("\\\\server\\share")]
    public void DirectoryLink_Parent_Null(string path)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var link = FileSystem.Local.GetDirectory(path);
        Assert.Equal(path, link.FullName);
        Assert.Null(link.Parent);
    }

    [Theory]
    [InlineData("C:\\")]
    [InlineData("\\\\server\\share")]
    public void GetDirectoryName_Null(string path)
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Null(FileSystem.Local.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("file.txt")]
    [InlineData("folder")]
    [InlineData("")]
    public void GetDirectoryName_NameWithoutSeparator_ReturnsNull(string path)
    {
        Assert.Null(FileSystem.Local.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("C:\\folder\\file.txt", "C:\\folder")]
    [InlineData("C:\\folder\\sub", "C:\\folder")]
    [InlineData("C:\\folder", "C:\\")]
    public void GetDirectoryName_WindowsPath(string path, string expected)
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Equal(expected, FileSystem.Local.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("\\\\server\\share\\folder", "\\\\server\\share")]
    [InlineData("\\\\server\\share\\folder\\sub", "\\\\server\\share\\folder")]
    public void GetDirectoryName_UncPath(string path, string expected)
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Equal(expected, FileSystem.Local.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("folder\\file.txt", "folder")]
    [InlineData("folder\\sub", "folder")]
    public void GetDirectoryName_RelativePath(string path, string expected)
    {
        if (!OperatingSystem.IsWindows())
            return;

        Assert.Equal(expected, FileSystem.Local.GetDirectoryName(path));
    }

    [Theory]
    [InlineData("C:")]
    [InlineData("C:\\reports")]
    [InlineData("C:reports")]
    [InlineData("\\\\?\\C:\\reports")]
    public void GetDirectory_LocalDriveLetter_DoesNotThrow(string fullName)
    {
        if (OperatingSystem.IsWindows())
            FileSystem.Local.GetDirectory(fullName);
    }

    [Theory]
    [InlineData("C:reports", "reports", null)]
    [InlineData("C:reports\\2026", "2026", "C:reports")]
    [InlineData("C:\\reports", "reports", "C:\\")]
    [InlineData("C:\\", "C:\\", null)]
    public void GetDirectory_LocalDriveLetter_IsNotPartOfTheName(string fullName, string name, string? parentFullName)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var directory = FileSystem.Local.GetDirectory(fullName);

        Assert.Equal(name, directory.Name);
        Assert.Equal(parentFullName, directory.ParentFullName);
        Assert.Equal(parentFullName, directory.Parent?.FullName);
    }

    [Theory]
    [InlineData("C:\\reports", "C:\\")]
    [InlineData("C:\\", null)]
    public void ParentFullName_InnerLocal_IsTheSameAsInLocal(string fullName, string? expected)
    {
        if (!OperatingSystem.IsWindows())
            return;

        var fileSystem = new FileSystem(new RecordingProxyOperations(FileSystem.Local));

        Assert.Equal(expected, FileSystem.Local.GetDirectory(fullName).ParentFullName);
        Assert.Equal(expected, fileSystem.GetDirectory(fullName).ParentFullName);
    }

    [Theory]
    [InlineData("notes.txt:hidden")]
    [InlineData("C:\\reports\\notes.txt:hidden")]
    public void GetFile_LocalColonInName_ThrowsOnWindows(string fullName)
    {
        if (OperatingSystem.IsWindows())
            Assert.Throws<ArgumentException>(() => FileSystem.Local.GetFile(fullName));
    }

    [Fact]
    public void GetFile_InnerLocalColonInName_ThrowsOnWindows()
    {
        if (OperatingSystem.IsWindows())
            Assert.Throws<ArgumentException>(() => new FileSystem(new RecordingProxyOperations(FileSystem.Local)).GetFile("C:\\reports\\notes.txt:hidden"));
    }

    [Fact]
    public void Rename_LocalInvalidNameCharacter_ThrowsOnWindows()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var file = FileSystem.Local.GetFile("C:\\reports\\notes.txt");

        foreach (var value in Path.GetInvalidFileNameChars())
            Assert.Throws<ArgumentException>(() => file.Rename("a" + value));
    }

    [Theory]
    [InlineData("C:\\Reports\\2026\\notes.txt", "c:\\reports", "2026\\notes.txt")]
    [InlineData("C:\\Reports\\notes.txt", "c:\\", "Reports\\notes.txt")]
    [InlineData("C:\\Reports\\notes.txt", "c:\\report", null)]
    public void GetRelativeNameTo_LocalLetterCase_FollowsTheHost(string fullName, string parentFullName, string? expected)
    {
        if (OperatingSystem.IsWindows())
            Assert.Equal(expected, FileSystem.Local.GetFile(fullName).GetRelativeNameTo(FileSystem.Local.GetDirectory(parentFullName)));
    }
}
