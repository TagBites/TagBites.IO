using System.Runtime.CompilerServices;
using TagBites.IO.Tests.Core;
using TagBites.Utils;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(DirectoryLink))]
public abstract class DirectoryLinkTests : UnitTestBase
{
    protected virtual bool HasRoot => true;
    private string WorkingDirectory => DefaultFileSystem.ReadOperations.GetLinkInfo(".")!.FullName;
    private bool HasRootedPaths => DefaultFileSystem.Features.HasFlag(FileSystemFeatures.RootedPaths);

    protected DirectoryLinkTests() { }
    protected DirectoryLinkTests(FileSystem fileSystem) : base(fileSystem) { }

    #region GetDirectoryAsync

    [Fact]
    public async Task GetDirectoryAsync_ExistingDirectory_HasTheSameFullNameAsGetDirectoryAsync()
    {
        var name = GetExistedDirectory().FullName;

        Assert.Equal(DefaultFileSystem.GetDirectory(name).FullName, (await DefaultFileSystem.GetDirectoryAsync(name)).FullName);
    }

    [Fact]
    public async Task GetDirectoryAsync_MissingDirectory_HasTheSameFullNameAsGetDirectoryAsync()
    {
        var name = GetDirectory().FullName;

        Assert.Equal(DefaultFileSystem.GetDirectory(name).FullName, (await DefaultFileSystem.GetDirectoryAsync(name)).FullName);
    }

    #endregion

    #region Type

    [Fact]
    public void Type_Valid_CorrectResult()
    {
        var directory = GetDirectory();

        Assert.Equal(FileSystemLinkType.Directory, directory.Type);
    }

    #endregion


    #region GetExistingLink

    [Fact]
    public void GetExistingLink_NoRelative_ReturnNull()
    {
        var result = GetDirectory().GetExistingLink("test");

        Assert.Null(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("\\")]
    public void GetExistingLink_ReturnSelf(string? relativeName)
    {
        var directory = GetDirectory();
        var result = directory.GetExistingLink(relativeName!);

        Assert.Equal(directory, result);
    }

    [Fact]
    public void GetExistingLink_ExistingFile_ReturnsFileLink()
    {
        var file = GetExistedFile();

        var result = file.Parent!.GetExistingLink(file.Name);

        Assert.IsType<FileLink>(result);
        Assert.Equal(file.FullName, result.FullName);
    }

    [Fact]
    public void Exists_DirectoryNameWithDot_IsDirectory()
    {
        var directory = GetExistedDirectory().GetDirectory("v1.2");
        directory.GetFile("notes.txt").WriteAllText("test");

        Assert.True(DefaultFileSystem.GetDirectory(directory.FullName).Exists);
        Assert.IsType<DirectoryLink>(directory.Parent!.GetExistingLink("v1.2"));
    }

    #endregion

    #region GetFile

    [Fact]
    public void GetFile_CorrectResult()
    {
        var directory = GetDirectory();

        var result = directory.GetFile("test");

        Assert.Equal("test", result.Name);
        Assert.Equal(FileSystemLinkType.File, result.Type);
        Assert.Equal(directory.FullName, result.ParentFullName);
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("2026/.")]
    [InlineData("2026/..")]
    [InlineData("2026/../")]
    [InlineData("2026\\..\\")]
    [InlineData("./")]
    public async Task GetFile_LastSegmentIsNotAName_ThrowsArgumentExceptionAsync(string name)
    {
        var directory = GetDirectory();

        Assert.Throws<ArgumentException>(() => directory.GetFile(name));
        await Assert.ThrowsAsync<ArgumentException>(() => directory.GetFileAsync(name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetFile_OwnNameAfterParentSegment_ReportsTheCurrentStateAsync(bool async)
    {
        var directory = GetDirectory();
        var name = "../" + directory.Name;

        Assert.Null(async ? await directory.GetExistingLinkAsync(name) : directory.GetExistingLink(name));
        Assert.False((async ? await directory.GetFileAsync(name) : directory.GetFile(name)).Exists);
    }

    #endregion

    #region GetDirectory

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("\\")]
    public void GetDirectory_ReturnSelf(string? relativeName)
    {
        var directory = GetDirectory();
        var result = directory.GetDirectory(relativeName!);

        Assert.Equal(directory, result);
    }

    #endregion

    #region Root

    [Fact]
    public void Root_Always_MatchesTheProviderContract()
    {
        Assert.Equal(HasRoot, DefaultFileSystem.Root != null);
    }

    [Fact]
    public void Root_WithSingleTopDirectory_IsNamedAfterTheSeparator()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(DefaultFileSystem.DirectorySeparatorString, root.FullName);
    }

    [Fact]
    public void Root_Always_Exists()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.True(root.Exists);
    }

    [Fact]
    public void Root_Always_IsDirectory()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(FileSystemLinkType.Directory, root.Type);
    }

    [Fact]
    public void Root_Always_HasNoParent()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Null(root.Parent);
    }

    [Fact]
    public void Root_ReadTwice_AreEqual()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(root, GetRoot());
    }

    [Fact]
    public void Root_AfterRefresh_StillExists()
    {
        if (GetRoot() is not { } root)
            return;

        root.RefreshInfo();

        Assert.True(root.Exists);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("\\")]
    public void Root_GetDirectory_ReturnsSelf(string? relativeName)
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(root, root.GetDirectory(relativeName!));
    }

    [Fact]
    public void GetDirectory_RootFullName_ReturnsRoot()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(root, DefaultFileSystem.GetDirectory(root.FullName));
    }

    [Fact]
    public async Task GetDirectoryAsync_RootFullName_ReturnsRootAsync()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.Equal(root, await DefaultFileSystem.GetDirectoryAsync(root.FullName));
    }

    [Fact]
    public void GetExisting_RootFullName_ReturnsDirectory()
    {
        if (GetRoot() is not { } root)
            return;

        Assert.IsType<DirectoryLink>(DefaultFileSystem.GetExisting(root.FullName));
    }

    [Fact]
    public void Root_Always_CanBeListed()
    {
        if (GetRoot() is not { } root)
            return;

        GetExistedDirectory();

        Assert.NotNull(root.GetLinks());
    }

    [Fact]
    public async Task Root_Always_CanBeListedAsync()
    {
        if (GetRoot() is not { } root)
            return;

        GetExistedDirectory();

        Assert.NotNull(await root.GetLinksAsync());
    }

    [Fact]
    public void Root_Links_AreNamedBelowIt()
    {
        if (GetRoot() is not { } root)
            return;

        GetExistedDirectory();

        var links = root.GetLinks();

        Assert.NotEmpty(links);
        foreach (var link in links)
            Assert.Equal(root.FullName, link.Parent?.FullName);
    }

    [Fact]
    public void Root_Links_Exist()
    {
        if (GetRoot() is not { } root)
            return;

        GetExistedDirectory();

        var links = root.GetLinks();

        Assert.NotEmpty(links);
        foreach (var link in links)
            Assert.True(link.Exists);
    }

    [Fact]
    public void GetDirectory_ThroughTheRootLink_HasTheSameFullNameAsFromTheFileSystem()
    {
        if (GetRoot() is not { } root)
            return;

        var directory = GetDirectory();
        var name = directory.FullName.TrimStart(DefaultFileSystem.DirectorySeparator);

        Assert.Equal(directory.FullName, root.GetDirectory(name).FullName);
    }

    [Fact]
    public void Create_ThroughTheRootLink_CreatesTheDirectory()
    {
        if (GetRoot() is not { } root)
            return;

        var directory = GetDirectory();
        var name = directory.FullName.TrimStart(DefaultFileSystem.DirectorySeparator);

        root.GetDirectory(name).Create();

        Assert.True(DefaultFileSystem.GetDirectory(directory.FullName).Exists);
    }

    [Fact]
    public void WriteAllText_ThroughTheRootLinkWithMissingParents_CreatesThem()
    {
        if (GetRoot() is not { } root)
            return;

        var directory = GetDirectory();
        var name = directory.FullName.TrimStart(DefaultFileSystem.DirectorySeparator);
        var path = name + DefaultFileSystem.DirectorySeparator + "reports" + DefaultFileSystem.DirectorySeparator + "summary.md";

        root.GetFile(path).WriteAllText("content");

        Assert.Equal("content", DefaultFileSystem.GetFile(directory.FullName + DefaultFileSystem.DirectorySeparator + "reports" + DefaultFileSystem.DirectorySeparator + "summary.md").ReadAllText());
    }

    [Fact]
    public void Root_GetFilesRecursive_ContainsWrittenFile()
    {
        if (!HasRootedPaths)
            return;

        var file = GetExistedFile();

        Assert.Contains(GetRoot()!.GetFiles("*", true), x => x.FullName == file.FullName);
    }

    private DirectoryLink? GetRoot()
    {
        var root = DefaultFileSystem.Root;
        Assert.Equal(HasRoot, root != null);

        return root;
    }

    #endregion

    #region RootedPaths

    [Fact]
    public void GetDirectory_RelativeName_MatchesTheProviderContract()
    {
        var name = GetDirectory().FullName.TrimStart(DefaultFileSystem.DirectorySeparator);

        var expected = HasRootedPaths ? DefaultFileSystem.DirectorySeparator + name : name;

        Assert.Equal(expected, DefaultFileSystem.GetDirectory(name).FullName);
    }

    [Fact]
    public void GetDirectory_RelativeAndRootedName_AreTheSameLink()
    {
        if (!HasRootedPaths)
            return;

        var name = GetDirectory().FullName.TrimStart(DefaultFileSystem.DirectorySeparator);

        var relative = DefaultFileSystem.GetDirectory(name);
        var rooted = DefaultFileSystem.GetDirectory(DefaultFileSystem.DirectorySeparator + name);

        Assert.Equal(rooted, relative);
        Assert.Equal(rooted.Parent, relative.Parent);
    }

    [Fact]
    public void Parent_RootedTopLevelDirectory_IsTheRoot()
    {
        if (!HasRootedPaths)
            return;

        Assert.Equal(GetRoot(), DefaultFileSystem.GetDirectory("reports").Parent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RelativePath_EveryOperation_KeepsTheRequestedNameAsync(bool async)
    {
        if (HasRootedPaths)
            return;

        await CheckRequestedNamesAsync(GetNameRelativeToWorkingDirectory(), async);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RelativePath_SameFile_KeepsTheContentAsync(bool async)
    {
        if (HasRootedPaths)
            return;

        await CheckRelativeNameOfTheSameFileAsync(GetNameRelativeToWorkingDirectory(), async);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RelativePath_NameInOtherLetterCase_TransfersTheContentAsync(bool async)
    {
        if (HasRootedPaths || DefaultFileSystem.UsesDriveLetters)
            return;

        await CheckRelativeNameInOtherLetterCaseAsync(GetNameRelativeToWorkingDirectory(), async);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("", true)]
    [InlineData("./", false)]
    [InlineData("./", true)]
    public async Task GetExisting_RelativePath_ReturnsTheAbsoluteLinkAsync(string prefix, bool async)
    {
        if (HasRootedPaths)
            return;

        var name = GetName();
        var file = DefaultFileSystem.GetFile(name);
        file.WriteAllText("content");

        var link = async ? await DefaultFileSystem.GetExistingAsync(prefix + name) : DefaultFileSystem.GetExisting(prefix + name);

        Assert.Equal(DefaultFileSystem.GetFile(PathUtils.Combine(WorkingDirectory, name)), link);
        Assert.Equal(WorkingDirectory, link!.Parent!.FullName);

        file.Delete();
    }

    #endregion

    #region Move

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_WithNestedContent_KeepsEveryFile()
    {
        var source = BuildTree();
        var destination = GetDirectory(2);

        source.Move(destination);

        Assert.False(source.Exists);
        Assert.Equal("top", destination.GetFile("top.txt").ReadAllText());
        Assert.Equal("nested", destination.GetFile("inner/nested.txt").ReadAllText());
        Assert.True(destination.GetDirectory("inner").Exists);
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.MoveAsync))]
    public async Task MoveAsync_WithNestedContent_KeepsEveryFileAsync()
    {
        var source = BuildTree();
        var destination = GetDirectory(2);

        await source.MoveAsync(destination);

        Assert.False(source.Exists);
        Assert.Equal("top", await destination.GetFile("top.txt").ReadAllTextAsync());
        Assert.Equal("nested", await destination.GetFile("inner/nested.txt").ReadAllTextAsync());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.Move))]
    public void Move_WithLargeFiles_KeepsContentIntact()
    {
        const int fileCount = 8;
        const int fileSize = 256 * 1024;

        var source = GetExistedDirectory(1);
        for (var i = 0; i < fileCount; i++)
        {
            using var content = new MemoryStream(BuildPayload((byte)('A' + i), fileSize));
            source.GetFile($"payload-{i}.bin").Write(content);
        }

        var destination = GetDirectory(2);
        source.Move(destination);

        Assert.False(source.Exists);

        for (var i = 0; i < fileCount; i++)
            Assert.Equal(BuildPayload((byte)('A' + i), fileSize), destination.GetFile($"payload-{i}.bin").ReadAllBytes());
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    [Trait("Category", nameof(FileSystemExtensions))]
    public async Task Transfer_DirectoryOntoItself_KeepsTheContentAsync(string operation, bool async, bool mounted)
    {
        var directory = mounted ? Mount(GetExistedDirectory()) : GetExistedDirectory();
        directory.GetFile("Reports/2026/Notes.txt").WriteAllText("content");

        await TransferAsync(operation, async, directory.GetDirectory("Reports"), directory.GetDirectory("Reports"));

        Assert.Equal("content", directory.GetFile("Reports/2026/Notes.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    [Trait("Category", nameof(FileSystemExtensions))]
    public async Task Transfer_DirectoryNameCaseChange_KeepsTheContentAsync(string operation, bool async, bool mounted)
    {
        var directory = mounted ? Mount(GetExistedDirectory()) : GetExistedDirectory();
        directory.GetFile("Reports/2026/Notes.txt").WriteAllText("content");

        await TransferAsync(operation, async, directory.GetDirectory("Reports"), directory.GetDirectory("reports"));

        Assert.Equal("content", directory.GetFile("reports/2026/Notes.txt").ReadAllText());
        if (operation == nameof(FileSystemExtensions.Move))
            Assert.Equal("reports", Assert.Single(directory.GetLinks()).Name);
    }

    private static byte[] BuildPayload(byte seed, int size)
    {
        var buffer = new byte[size];

        for (var i = 0; i < size; i++)
            buffer[i] = (byte)(seed + i % 17);

        return buffer;
    }

    private DirectoryLink BuildTree()
    {
        var directory = GetExistedDirectory(1);
        directory.GetFile("top.txt").WriteAllText("top");

        var inner = directory.GetDirectory("inner");
        inner.Create();
        inner.GetFile("nested.txt").WriteAllText("nested");

        return directory;
    }

    #endregion

    #region Create

    [Fact]
    public void Create_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        directory.Create();

        Assert.True(directory.Exists);
    }

    [Fact]
    public void Create_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();

        directory.Create();

        Assert.True(directory.Exists);
    }

    [Fact]
    public void Create_ContainsFiles_PositiveResult()
    {
        var directory = GetDirectory();
        var file = directory.GetFile("test.txt");
        directory.Create();

        Assert.True(directory.Exists);
        Assert.False(file.Exists);
    }

    [Fact]
    public void Create_ContainsSubdirectories_PositiveResult()
    {
        var directory = GetDirectory();
        var subDirectory = directory.GetDirectory("test");
        directory.Create();

        Assert.True(directory.Exists);
        Assert.False(subDirectory.Exists);
    }

    #endregion

    #region CreateAsync

    [Fact]
    public async Task CreateAsync_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        await directory.CreateAsync();

        Assert.True(directory.Exists);
    }

    [Fact]
    public async Task CreateAsync_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();

        await directory.CreateAsync();

        Assert.True(directory.Exists);
    }

    [Fact]
    public async Task CreateAsync_ContainsFiles_PositiveResult()
    {
        var directory = GetDirectory();
        var file = await directory.GetFileAsync("test.txt");
        await directory.CreateAsync();

        Assert.True(directory.Exists);
        Assert.False(file.Exists);
    }

    [Fact]
    public async Task CreateAsync_ContainsSubdirectories_PositiveResult()
    {
        var directory = GetDirectory();
        var subDirectory = await directory.GetDirectoryAsync("test");
        await directory.CreateAsync();

        Assert.True(directory.Exists);
        Assert.False(subDirectory.Exists);
    }

    #endregion

    #region Delete

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Delete_ContainsFileInUse_ThrowIOException(bool recursive)
    {
        if (DefaultFileSystem != FileSystem.Local || !OperatingSystem.IsWindows())
            return;

        var file = GetExistedFile();
        var directory = file.Parent!;

        using (file.OpenRead())
            Assert.Throws<IOException>(() => directory.Delete(recursive));

        Assert.True(directory.Exists);
    }

    [Fact]
    public void Delete_ContainsFiles_ThrowIOException()
    {
        var file = GetExistedFile();
        var directory = file.Parent;

        Assert.NotNull(directory);
        Assert.Throws<IOException>(() => directory.Delete());
        Assert.True(directory.Exists);
    }

    [Fact]
    public void Delete_ContainsSubdirectories_ThrowIOException()
    {
        var directory = GetExistedDirectory();
        directory.GetDirectory("test").Create();

        Assert.Throws<IOException>(() => directory.Delete());
        Assert.True(directory.Exists);
    }

    [Fact]
    public void Delete_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        directory.Delete();

        Assert.False(directory.Exists);
    }

    [Fact]
    public void Delete_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();
        directory.Delete();

        Assert.False(directory.Exists);
    }

    [Fact]
    public void Delete_Recursive_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        directory.Delete(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public void Delete_Recursive_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();
        directory.Delete(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public void Delete_Recursive_ContainsFiles_PositiveResult()
    {
        var file = GetExistedFile();
        var directory = file.Parent;
        directory!.Delete(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public void Delete_Recursive_ContainsSubdirectories_PositiveResult()
    {
        var directory = GetExistedDirectory();
        directory.GetDirectory("test").Create();
        directory.Delete(true);

        Assert.False(directory.Exists);
    }

    #endregion

    #region DeleteAsync

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteAsync_ContainsFileInUse_ThrowIOException(bool recursive)
    {
        if (DefaultFileSystem != FileSystem.Local || !OperatingSystem.IsWindows())
            return;

        var file = GetExistedFile();
        var directory = file.Parent!;

        await using (await file.OpenAsync(FileAccess.Read))
            await Assert.ThrowsAsync<IOException>(() => directory.DeleteAsync(recursive));

        Assert.True(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_ContainsFiles_ThrowIOException()
    {
        var file = GetExistedFile();
        var directory = file.Parent;

        Assert.NotNull(directory);
        await Assert.ThrowsAsync<IOException>(() => directory.DeleteAsync());
        Assert.True(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_ContainsSubdirectories_ThrowIOException()
    {
        var directory = GetExistedDirectory();
        await (await directory.GetDirectoryAsync("test")).CreateAsync();

        await Assert.ThrowsAsync<IOException>(() => directory.DeleteAsync());
        Assert.True(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        await directory.DeleteAsync();

        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();
        await directory.DeleteAsync();

        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_Recursive_NonExistent_PositiveResult()
    {
        var directory = GetDirectory();
        await directory.DeleteAsync(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_Recursive_Existent_PositiveResult()
    {
        var directory = GetExistedDirectory();
        await directory.DeleteAsync(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_Recursive_ContainsFiles_PositiveResult()
    {
        var file = GetExistedFile();
        var directory = file.Parent;
        await directory!.DeleteAsync(true);

        Assert.False(directory.Exists);
    }

    [Fact]
    public async Task DeleteAsync_Recursive_ContainsSubdirectories_PositiveResult()
    {
        var directory = GetExistedDirectory();
        await (await directory.GetDirectoryAsync("test")).CreateAsync();
        await directory.DeleteAsync(true);

        Assert.False(directory.Exists);
    }

    #endregion

    #region GetFiles

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*b*", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*c", true)]
    public void GetFiles_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = directory.GetFiles(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 3)]
    [InlineData("*b*", false, 2)]
    [InlineData(null, true, 6)]
    [InlineData("*c", true, 2)]
    public void GetFiles_CorrectResult(string? searchPattern, bool recursive, int expectedDirectoriesCount)
    {
        var directory = GetDirectory();
        // Level 0
        directory.GetFile("a").WriteAllText("test");
        directory.GetFile("ab").WriteAllText("test");
        directory.GetFile("abc").WriteAllText("test");
        // Level 1
        var directory1 = directory.GetDirectory("1");
        directory1.Create();
        directory1.GetFile("a").WriteAllText("test");
        directory1.GetFile("ab").WriteAllText("test");
        var directory2 = directory.GetDirectory("2");
        directory2.Create();
        // Level 2
        var directory11 = directory1.GetDirectory("11");
        directory11.Create();
        directory11.GetFile("abc").WriteAllText("test");

        var files = directory.GetFiles(searchPattern, recursive);

        Assert.Equal(expectedDirectoriesCount, files.Count);
    }

    #endregion

    #region GetFilesAsync

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*b*", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*c", true)]
    public async Task GetFilesAsync_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = await directory.GetFilesAsync(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 3)]
    [InlineData("*b*", false, 2)]
    [InlineData(null, true, 6)]
    [InlineData("*c", true, 2)]
    public async Task GetFilesAsync_CorrectResult(string? searchPattern, bool recursive, int expectedFilesCount)
    {
        var directory = GetExistedDirectory();
        // Level 0
        await (await directory.GetFileAsync("a")).WriteAllTextAsync("test");
        await (await directory.GetFileAsync("ab")).WriteAllTextAsync("test");
        await (await directory.GetFileAsync("abc")).WriteAllTextAsync("test");
        // Level 1
        var directory1 = await directory.GetDirectoryAsync("1");
        await directory1.CreateAsync();
        await (await directory1.GetFileAsync("a")).WriteAllTextAsync("test");
        await (await directory1.GetFileAsync("ab")).WriteAllTextAsync("test");
        var directory2 = await directory.GetDirectoryAsync("2");
        await directory2.CreateAsync();
        // Level 2
        var directory11 = await directory1.GetDirectoryAsync("11");
        await directory11.CreateAsync();
        await (await directory11.GetFileAsync("abc")).WriteAllTextAsync("test");

        var files = await directory.GetFilesAsync(searchPattern, recursive);

        Assert.Equal(expectedFilesCount, files.Count);
    }

    #endregion

    #region GetDirectories

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*test", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*test", true)]
    public void GetDirectories_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = directory.GetDirectories(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 2)]
    [InlineData("*1*", false, 1)]
    [InlineData(null, true, 4)]
    [InlineData("1*", true, 3)]
    public void GetDirectories_CorrectResult(string? searchPattern, bool recursive, int expectedFilesCount)
    {
        var directory = GetDirectory();
        // Level 0
        directory.GetFile("a").WriteAllText("test");
        // Level 1
        var directory1 = directory.GetDirectory("1");
        directory1.Create();
        directory1.GetFile("a").WriteAllText("test");
        directory1.GetFile("ab").WriteAllText("test");
        var directory2 = directory.GetDirectory("2");
        directory2.Create();
        // Level 2
        var directory11 = directory1.GetDirectory("11");
        directory11.Create();
        directory11.GetFile("abc").WriteAllText("test");
        var directory12 = directory1.GetDirectory("12");
        directory12.Create();

        var directories = directory.GetDirectories(searchPattern, recursive);

        Assert.Equal(expectedFilesCount, directories.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLinks_RecursiveWithNestedFile_ListsEveryDirectoryAsync(bool async)
    {
        var directory = GetDirectory();
        directory.GetFile("archive/2026/notes.txt").WriteAllText("notes");

        var links = async ? await directory.GetDirectoriesAsync("*", true) : directory.GetDirectories("*", true);

        Assert.Equal(["2026", "archive"], links.Select(x => x.Name).Order(StringComparer.Ordinal));
    }

    #endregion

    #region GetDirectoriesAsync

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*test", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*test", true)]
    public async Task GetDirectoriesAsync_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = await directory.GetDirectoriesAsync(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 2)]
    [InlineData("*1*", false, 1)]
    [InlineData(null, true, 4)]
    [InlineData("1*", true, 3)]
    public async Task GetDirectoriesAsync_CorrectResult(string? searchPattern, bool recursive, int expectedDirectoriesCount)
    {
        var directory = GetDirectory();
        // Level 0
        await (await directory.GetFileAsync("a")).WriteAllTextAsync("test");
        // Level 1
        var directory1 = await directory.GetDirectoryAsync("1");
        await directory1.CreateAsync();
        await (await directory1.GetFileAsync("a")).WriteAllTextAsync("test");
        await (await directory1.GetFileAsync("ab")).WriteAllTextAsync("test");
        var directory2 = await directory.GetDirectoryAsync("2");
        await directory2.CreateAsync();
        // Level 2
        var directory11 = await directory1.GetDirectoryAsync("11");
        await directory11.CreateAsync();
        await (await directory11.GetFileAsync("abc")).WriteAllTextAsync("test");
        var directory12 = await directory1.GetDirectoryAsync("12");
        await directory12.CreateAsync();

        var directories = await directory.GetDirectoriesAsync(searchPattern, recursive);

        Assert.Equal(expectedDirectoriesCount, directories.Count);
    }

    #endregion

    #region GetLinks

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*b*", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*c", true)]
    public void GetLinks_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = directory.GetLinks(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 5)]
    [InlineData("*1*", false, 2)]
    [InlineData(null, true, 9)]
    [InlineData("*2", true, 3)]
    public void GetLinks_CorrectResult(string? searchPattern, bool recursive, int expectedDirectoriesCount)
    {
        var directory = GetDirectory();
        //Level 0
        directory.GetFile("a1").WriteAllText("test");
        directory.GetFile("ab").WriteAllText("test");
        directory.GetFile("abc").WriteAllText("test");
        // Level 1
        var directory1 = directory.GetDirectory("1");
        directory1.Create();
        directory1.GetFile("a2").WriteAllText("test");
        directory1.GetFile("ab1").WriteAllText("test");
        var directory2 = directory.GetDirectory("2");
        directory2.Create();
        // Level 2
        var directory11 = directory1.GetDirectory("11");
        directory11.Create();
        directory11.GetFile("abc2").WriteAllText("test");

        var files = directory.GetLinks(searchPattern, recursive);

        Assert.Equal(expectedDirectoriesCount, files.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLinks_Recursive_ReturnsFullNamesAsync(bool async)
    {
        var directory = GetExistedDirectory();
        foreach (var name in new[] { "reports", "reports/2026", "reports/v1.2" })
            directory.GetDirectory(name).Create();
        foreach (var name in new[] { "reports/2026/notes.txt", "reports/v1.2/notes.txt" })
            directory.GetFile(name).WriteAllText("test");

        var links = async ? await directory.GetLinksAsync("*", true) : directory.GetLinks("*", true);

        var reports = directory.GetDirectory("reports");
        Assert.Equal(
            [reports.FullName, reports.GetDirectory("2026").FullName, reports.GetFile("2026/notes.txt").FullName, reports.GetDirectory("v1.2").FullName, reports.GetFile("v1.2/notes.txt").FullName],
            links.Select(x => x.FullName).Order(StringComparer.Ordinal));
        Assert.Equal(3, links.Count(x => x.Type == FileSystemLinkType.Directory));
    }

    #endregion

    #region GetLinksAsync

    [Theory]
    [InlineData(null, false)]
    [InlineData("*", false)]
    [InlineData("*b*", false)]
    [InlineData(null, true)]
    [InlineData("*", true)]
    [InlineData("*c", true)]
    public async Task GetLinksAsync_Empty_CorrectResult(string? searchPattern, bool recursive)
    {
        var directory = GetDirectory();
        var files = await directory.GetLinksAsync(searchPattern, recursive);

        Assert.Empty(files);
    }

    [Theory]
    [InlineData(null, false, 5)]
    [InlineData("*1*", false, 2)]
    [InlineData(null, true, 9)]
    [InlineData("*2", true, 3)]
    public async Task GetLinksAsync_CorrectResult(string? searchPattern, bool recursive, int expectedDirectoriesCount)
    {
        var directory = GetDirectory();
        // Level 0
        await (await directory.GetFileAsync("a1")).WriteAllTextAsync("test");
        await (await directory.GetFileAsync("ab")).WriteAllTextAsync("test");
        await (await directory.GetFileAsync("abc")).WriteAllTextAsync("test");
        // Level 1
        var directory1 = await directory.GetDirectoryAsync("1");
        await directory1.CreateAsync();
        await (await directory1.GetFileAsync("a2")).WriteAllTextAsync("test");
        await (await directory1.GetFileAsync("ab1")).WriteAllTextAsync("test");
        var directory2 = await directory.GetDirectoryAsync("2");
        await directory2.CreateAsync();
        // Level 2
        var directory11 = await directory1.GetDirectoryAsync("11");
        await directory11.CreateAsync();
        await (await directory11.GetFileAsync("abc2")).WriteAllTextAsync("test");

        var files = await directory.GetLinksAsync(searchPattern, recursive);

        Assert.Equal(expectedDirectoriesCount, files.Count);
    }

    #endregion

    #region CreateWatcher

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CreateWatcher_CorrectResult(bool recursive)
    {
        var directory = GetExistedDirectory();
        var watcher = directory.CreateWatcher(recursive);

        Assert.NotNull(watcher);
    }

    #endregion

    #region SpecialCharacters

    [Theory]
    [InlineData("directory with spaces")]
    [InlineData("directory-with-dashes_and_underscores")]
    [InlineData("directory (with parens) [and brackets]")]
    [InlineData("directory's apostrophe & ampersand + plus % percent")]
    [InlineData("unicode-日本語-directory")]
    [InlineData("emoji-😀-directory")]
    public void Create_SpecialCharactersInName_Succeeds(string directoryName)
    {
        if (DefaultFileSystem.Kind == "ftp" && directoryName.Contains('%'))
            return;

        var directory = GetDirectory().GetDirectory(directoryName);

        directory.Create();

        Assert.True(directory.Exists);
        Assert.Equal(directoryName, directory.Name);
    }

    #endregion

    #region DeepNesting

    [Fact]
    public void Create_DeeplyNestedPath_CreatesEveryMissingAncestor()
    {
        var directory = GetDirectory();
        for (var i = 0; i < 15; i++)
            directory = directory.GetDirectory($"level{i}");

        directory.Create();

        Assert.True(directory.Exists);

        var current = directory;
        for (var i = 0; i < 15; i++)
        {
            Assert.NotNull(current);
            Assert.True(current.Exists);
            current = current.Parent;
        }
    }

    [Fact]
    public void GetFile_DeeplyNestedPath_WriteAllTextCreatesEveryMissingAncestor()
    {
        var directory = GetDirectory();
        for (var i = 0; i < 15; i++)
            directory = directory.GetDirectory($"level{i}");

        var file = directory.GetFile("deep.txt");
        file.WriteAllText("content");

        Assert.Equal("content", file.ReadAllText());
        Assert.True(directory.Exists);
    }

    #endregion

    #region GetExistingLinkAsync

    [Fact]
    [Trait("Category", nameof(DirectoryLink.GetExistingLinkAsync))]
    public async Task GetExistingLinkAsync_ExistingFile_ReturnsFileLinkAsync()
    {
        var directory = GetExistedDirectory();
        directory.GetFile("a.txt").WriteAllText("content");

        var link = await directory.GetExistingLinkAsync("a.txt");

        Assert.IsType<FileLink>(link);
        Assert.Equal(directory.GetFile("a.txt").FullName, link.FullName);
    }

    [Fact]
    [Trait("Category", nameof(DirectoryLink.GetExistingLinkAsync))]
    public async Task GetExistingLinkAsync_ExistingDirectory_ReturnsDirectoryLinkAsync()
    {
        var directory = GetExistedDirectory();
        directory.GetDirectory("child").Create();

        var link = await directory.GetExistingLinkAsync("child");

        Assert.IsType<DirectoryLink>(link);
    }

    [Fact]
    [Trait("Category", nameof(DirectoryLink.GetExistingLinkAsync))]
    public async Task GetExistingLinkAsync_MissingLink_ReturnsNullAsync()
    {
        var directory = GetExistedDirectory();

        Assert.Null(await directory.GetExistingLinkAsync("missing.txt"));
    }

    [Fact]
    [Trait("Category", nameof(DirectoryLink.GetExistingLinkAsync))]
    public async Task GetExistingLinkAsync_EmptyName_ReturnsTheDirectoryItselfAsync()
    {
        var directory = GetExistedDirectory();

        var link = await directory.GetExistingLinkAsync(string.Empty);

        Assert.Same(directory, link);
    }

    #endregion

    #region Helpers

    protected virtual string GetNameRelativeToWorkingDirectory([CallerMemberName] string memberName = "", [CallerLineNumber] int lineNumber = 0) => GetName(null, memberName, lineNumber);

    private async Task CheckRelativeNameOfTheSameFileAsync(string name, bool async)
    {
        var directory = DefaultFileSystem.GetDirectory(name);
        var sameDirectory = DefaultFileSystem.GetDirectory(PathUtils.Combine(WorkingDirectory, name));
        var file = directory.GetFile("notes.txt");
        file.WriteAllText("notes");

        if (async)
        {
            await file.MoveAsync(sameDirectory.GetFile("notes.txt"), true);
            await sameDirectory.GetFile("notes.txt").CopyAsync(DefaultFileSystem.GetFile($"./{name}/notes.txt"), true);
            await directory.CopyAsync(sameDirectory, true);
        }
        else
        {
            file.Move(sameDirectory.GetFile("notes.txt"), true);
            sameDirectory.GetFile("notes.txt").Copy(DefaultFileSystem.GetFile($"./{name}/notes.txt"), true);
            directory.Copy(sameDirectory, true);
        }

        Assert.Equal("notes", DefaultFileSystem.GetFile(file.FullName).ReadAllText());
        sameDirectory.Delete(true);
    }
    private async Task CheckRelativeNameInOtherLetterCaseAsync(string name, bool async)
    {
        var source = DefaultFileSystem.GetFile(name + "-a.txt");
        var destination = DefaultFileSystem.GetFile(name + "-A.txt");
        source.WriteAllText("notes");
        destination.WriteAllText("summary");

        if (async)
            await source.CopyAsync(destination, true);
        else
            source.Copy(destination, true);
        Assert.Equal("notes", DefaultFileSystem.GetFile(destination.FullName).ReadAllText());

        source.WriteAllText("report");
        if (async)
            await source.MoveAsync(destination, true);
        else
            source.Move(destination, true);
        Assert.Equal("report", DefaultFileSystem.GetFile(destination.FullName).ReadAllText());
        Assert.False(DefaultFileSystem.GetFile(source.FullName).Exists);

        destination.Delete();
    }
    private async Task CheckRequestedNamesAsync(string name, bool async)
    {
        var directory = DefaultFileSystem.GetDirectory(name);
        var file = directory.GetFile("2026/notes.txt");
        var movedFile = directory.GetFile("2026/summary.txt");
        var movedDirectory = directory.GetDirectory("archive");
        var metadata = new FileSystemLinkMetadata { LastWriteTime = new DateTime(2026, 1, 2, 3, 4, 6) };

        if (async)
        {
            await file.WriteAllTextAsync("content");
            await file.UpdateMetadataAsync(metadata);
            await file.MoveAsync(movedFile);
            await file.Parent!.MoveAsync(movedDirectory);
        }
        else
        {
            file.WriteAllText("content");
            file.UpdateMetadata(metadata);
            file.Move(movedFile);
            file.Parent!.Move(movedDirectory);
        }

        var links = async ? await directory.GetLinksAsync("*", true) : directory.GetLinks("*", true);
        Assert.Equal([movedDirectory.FullName, movedDirectory.GetFile("summary.txt").FullName], links.Select(x => x.FullName).Order());
        Assert.StartsWith(name, links[0].FullName);
        Assert.Equal(["summary.txt"], movedDirectory.GetLinks().Select(x => x.Name));
        Assert.Equal("content", links.OfType<FileLink>().Single().ReadAllText());

        directory.Delete(true);
        Assert.False(DefaultFileSystem.GetDirectory(name).Exists);
    }

    #endregion
}
