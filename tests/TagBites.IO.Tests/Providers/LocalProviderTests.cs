using System.Runtime.CompilerServices;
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
public class LocalFileSystemStructureLinkTests : FileSystemStructureLinkTests;

[Trait("Provider", "Local")]
[Trait("Category", nameof(FileSystem))]
public class LocalFileSystemTests
{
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
