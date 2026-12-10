using System.Globalization;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

public class VirtualFileSystemTests
{
    [Fact]
    public void ToDirectory_MountedDirectory_ReadsBackingContent()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("mounted/file.txt").ReadAllText());
    }

    [Fact]
    public void ToDirectory_Aliases_AllNamesResolveToSameContent()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "aa1", "aa2") }
        };
        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("a/file.txt").ReadAllText());
        Assert.Equal("hello", root.GetFile("aa1/file.txt").ReadAllText());
        Assert.Equal("hello", root.GetFile("aa2/file.txt").ReadAllText());
    }

    [Fact]
    public void Entries_RemovedEntry_ReleasesItsAliases()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory();
        var entry = new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "aa1");
        virtualDirectory.Entries.Add(entry);
        virtualDirectory.Entries.Remove(entry);

        // Re-adding the same aliases must not collide with registrations left over from the removed entry.
        virtualDirectory.Entries.Add(new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "aa1"));
        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("aa1/file.txt").ReadAllText());
    }

    [Fact]
    public void ToDirectory_NestedEmptyVirtualDirectory_ListsMountedChildren()
    {
        var backing1 = MemoryFileSystem.CreateMemory();
        var backing2 = MemoryFileSystem.CreateMemory();

        var virtualDirectory = new VirtualDirectory
        {
            Entries =
            {
                new VirtualDirectoryEntry("b")
                {
                    Entries =
                    {
                        new VirtualDirectoryEntry(backing1.GetDirectory("/"), "a1"),
                        new VirtualDirectoryEntry(backing2.GetDirectory("/"), "b1")
                    }
                }
            }
        };
        var root = virtualDirectory.ToDirectory();

        var names = root.GetDirectory("b").GetDirectories().Select(x => x.Name).OrderBy(x => x).ToList();
        Assert.Equal(new[] { "a1", "b1" }, names);
    }

    [Fact]
    public void WriteFile_ThroughMountedDirectory_WritesToBackingFileSystem()
    {
        var backing = MemoryFileSystem.CreateMemory();

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        root.GetFile("mounted/new.txt").WriteAllText("written through virtual path");

        Assert.Equal("written through virtual path", backing.GetFile("new.txt").ReadAllText());
    }

    [Fact]
    public void CreateDirectory_NewSubdirectoryUnderMount_CreatesOnBackingFileSystem()
    {
        var backing = MemoryFileSystem.CreateMemory();

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        root.GetDirectory("mounted/sub").Create();

        Assert.True(backing.GetDirectory("sub").Exists);
    }

    [Fact]
    public void CreateDirectory_OnPureVirtualNode_IsNoOpBecauseItAlreadyExists()
    {
        // A pure virtual node always reports Exists == true because it is already part of the configured tree, so Create() is a no-op.
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry("b") }
        };
        var root = virtualDirectory.ToDirectory();
        var directory = root.GetDirectory("b");

        directory.Create();

        Assert.True(directory.Exists);
    }

    [Fact]
    public void CreateDirectory_DirectlyUnderVirtualDirectory_ThrowsBecauseParentIsReadOnly()
    {
        // VirtualDirectory.IsReadOnly is always true - creation works only inside a mounted subtree.
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry("b") }
        };
        var root = virtualDirectory.ToDirectory();

        Assert.Throws<IOException>(() => root.GetDirectory("does-not-exist").Create());
    }

    [Fact]
    public void IsVirtualLink_MountedFile_ReturnsTrueAndExtractsRealSourceLink()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();
        var link = root.GetFile("mounted/file.txt");

        Assert.True(VirtualFileSystem.IsVirtualLink(link));

        var source = VirtualFileSystem.TryExtractSourceLink(link);
        Assert.NotNull(source);
        Assert.Equal(backing, source.FileSystem);
    }

    [Fact]
    public void IsVirtualLink_PureVirtualDirectory_ReturnsFalseAndNoSourceLink()
    {
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry("b") }
        };
        var root = virtualDirectory.ToDirectory();
        var link = root.GetDirectory("b");

        Assert.False(VirtualFileSystem.IsVirtualLink(link));
        Assert.Null(VirtualFileSystem.TryExtractSourceLink(link));
    }

    [Fact]
    public void EntriesResolve_LazyContent_ResolvesEntriesOnDemand()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory();
        var resolveCount = 0;
        virtualDirectory.EntriesResolve += (_, e) =>
        {
            resolveCount++;
            e.Entries.Add(new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted"));
        };

        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("mounted/file.txt").ReadAllText());
        Assert.Equal(1, resolveCount);
    }

    [Fact]
    public void IsUpToDateResolve_ReportsNotUpToDate_ResolvesEntriesAgain()
    {
        var virtualDirectory = new VirtualDirectory();
        var resolveCount = 0;
        virtualDirectory.EntriesResolve += (_, _) => resolveCount++;
        virtualDirectory.IsUpToDateResolve += (_, e) => e.IsUpToDate = false;

        var root = virtualDirectory.ToDirectory();
        root.GetFiles();
        root.GetFiles();

        Assert.Equal(2, resolveCount);
    }

    [Fact]
    public void IsUpToDateResolve_ReportsUpToDate_KeepsResolvedEntries()
    {
        var virtualDirectory = new VirtualDirectory();
        var resolveCount = 0;
        virtualDirectory.EntriesResolve += (_, _) => resolveCount++;
        virtualDirectory.IsUpToDateResolve += (_, _) => { };

        var root = virtualDirectory.ToDirectory();
        root.GetFiles();
        root.GetFiles();

        Assert.Equal(1, resolveCount);
    }

    [Fact]
    public void EntriesResolve_WaitFor_IsAwaitedBeforeEntriesAreUsed()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory();
        virtualDirectory.EntriesResolve += (_, e) => e.WaitFor(Task.Run(async () =>
        {
            await Task.Delay(20);
            e.Entries.Add(new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted"));
        }));

        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("mounted/file.txt").ReadAllText());
    }

    [Fact]
    public void EntriesResolve_WaitForNull_ThrowsArgumentNullException()
    {
        var virtualDirectory = new VirtualDirectory();
        virtualDirectory.EntriesResolve += (_, e) => e.WaitFor(null!);

        var root = virtualDirectory.ToDirectory();

        Assert.ThrowsAny<ArgumentNullException>(() => root.GetFiles());
    }

    [Fact]
    public void Entries_AfterToDirectory_IsReadOnly()
    {
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry("b") }
        };

        virtualDirectory.ToDirectory();

        Assert.True(virtualDirectory.Entries.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => virtualDirectory.Entries.Add(new VirtualDirectoryEntry("c")));
    }

    [Fact]
    public void NeedRefresh_ForcesEntriesToResolveAgain()
    {
        var virtualDirectory = new VirtualDirectory();
        var resolveCount = 0;
        virtualDirectory.EntriesResolve += (_, _) => resolveCount++;

        var root = virtualDirectory.ToDirectory();
        root.GetFiles();
        root.GetFiles();

        virtualDirectory.NeedRefresh();
        root.GetFiles();

        Assert.Equal(2, resolveCount);
    }

    [Fact]
    public void Watcher_FileUnderMount_RaisesChangedForTheWatchedLink()
    {
        var backing = MemoryFileSystem.CreateMemory();
        var file = backing.GetFile("/file.txt");
        file.WriteAllText("first");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        using var watcher = root.GetFile("mounted/file.txt").CreateWatcher();
        var changed = new List<FileSystemLinkChangeEventArgs>();
        watcher.Changed += (_, e) => changed.Add(e);

        file.WriteAllText("second");

        Assert.NotEmpty(changed);
        Assert.All(changed, x => Assert.Equal("/mounted/file.txt", x.Link.FullName));
        Assert.All(changed, x => Assert.Equal(FileSystemLinkEventType.Change, x.EventType));
    }

    [Fact]
    public void Watcher_DirectoryUnderMount_ReportsTheWatchedDirectoryNotTheChangedChild()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("/child.txt").WriteAllText("first");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        using var watcher = root.GetDirectory("mounted").CreateWatcher();
        var changed = new List<FileSystemLinkChangeEventArgs>();
        watcher.Changed += (_, e) => changed.Add(e);

        backing.GetFile("/child.txt").WriteAllText("second");

        // Intentional - the proxy rewrites every event onto the watched link, so the changed child is not identifiable.
        Assert.NotEmpty(changed);
        Assert.All(changed, x => Assert.Equal("/mounted", x.Link.FullName));
    }

    [Fact]
    public void Watcher_Disposed_ReleasesTheBackingWatcher()
    {
        var backing = MemoryFileSystem.CreateMemory();
        var file = backing.GetFile("/file.txt");
        file.WriteAllText("first");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var root = virtualDirectory.ToDirectory();

        var watcher = root.GetFile("mounted/file.txt").CreateWatcher();
        var changed = 0;
        watcher.Changed += (_, _) => changed++;

        watcher.Dispose();
        file.WriteAllText("second");

        Assert.Equal(0, changed);
    }

    [Fact]
    public void ToDirectory_TurkishCulture_ResolvesNameCaseInsensitively()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            var backing = MemoryFileSystem.CreateMemory();
            backing.GetFile("file.txt").WriteAllText("hello");

            var virtualDirectory = new VirtualDirectory
            {
                Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "Images") }
            };
            var root = virtualDirectory.ToDirectory();

            Assert.Equal("hello", root.GetFile("images/file.txt").ReadAllText());
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Entries_DuplicateAlias_LeavesTheCollectionUnchanged()
    {
        var backing = MemoryFileSystem.CreateMemory();

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "shared") }
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            virtualDirectory.Entries.Add(new VirtualDirectoryEntry(backing.GetDirectory("/"), "b", "shared")));

        Assert.Single(virtualDirectory.Entries);
    }

    [Fact]
    public void Entries_RemovingAnEntryThatFailedToInsert_KeepsTheOriginalAlias()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "shared") }
        };

        try { virtualDirectory.Entries.Add(new VirtualDirectoryEntry(backing.GetDirectory("/"), "b", "shared")); }
        catch (ArgumentException) { /* the collision under test */ }

        while (virtualDirectory.Entries.Count > 1)
            virtualDirectory.Entries.RemoveAt(virtualDirectory.Entries.Count - 1);

        var root = virtualDirectory.ToDirectory();

        Assert.Equal("hello", root.GetFile("shared/file.txt").ReadAllText());
    }

    #region File system identity

    [Fact]
    public void FileSystem_VirtualRoot_ReportsVirtualKindAndNoName()
    {
        var root = new VirtualDirectory().ToDirectory();

        Assert.Equal(KnowFileSystemKind.Virtual, root.FileSystem.Kind);
        Assert.Null(root.FileSystem.Name);
    }

    #endregion

    #region Asynchronous operations

    [Fact]
    public async Task WriteFileAsync_ThroughMountedDirectory_WritesToBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();

        await root.GetFile("mounted/report.txt").WriteAllTextAsync("written asynchronously");

        Assert.Equal("written asynchronously", await backing.GetFile("report.txt").ReadAllTextAsync());
    }

    [Fact]
    public async Task ReadFileAsync_ThroughMountedDirectory_ReadsBackingContentAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("backing content");

        Assert.Equal("backing content", await root.GetFile("mounted/report.txt").ReadAllTextAsync());
    }

    [Fact]
    public async Task CreateDirectoryAsync_NewSubdirectoryUnderMount_CreatesOnBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();

        await root.GetDirectory("mounted/reports").CreateAsync();

        Assert.True(backing.GetDirectory("reports").Exists);
    }

    [Fact]
    public async Task MoveFileAsync_UnderMount_MovesOnBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("draft.txt").WriteAllText("content");

        await root.GetFile("mounted/draft.txt").MoveAsync(root.GetFile("mounted/final.txt"));

        Assert.False(backing.GetFile("draft.txt").Exists);
        Assert.Equal("content", backing.GetFile("final.txt").ReadAllText());
    }

    [Fact]
    public async Task MoveDirectoryAsync_UnderMount_MovesOnBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("drafts/report.txt").WriteAllText("content");

        await root.GetDirectory("mounted/drafts").MoveAsync(root.GetDirectory("mounted/final"));

        Assert.False(backing.GetDirectory("drafts").Exists);
        Assert.Equal("content", backing.GetFile("final/report.txt").ReadAllText());
    }

    [Fact]
    public async Task GetLinksAsync_MountedDirectory_ListsBackingContentAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("content");
        backing.GetDirectory("archive").Create();

        var links = await root.GetDirectory("mounted").GetLinksAsync();

        Assert.Equal(["archive", "report.txt"], links.Select(x => x.Name).OrderBy(x => x));
    }

    [Fact]
    public async Task GetLinksAsync_VirtualDirectory_ListsEntriesAsync()
    {
        var (_, root) = CreateMountedRoot();

        var links = await root.GetLinksAsync();

        Assert.Equal(["mounted"], links.Select(x => x.Name));
    }

    [Fact]
    public async Task UpdateMetadataAsync_FileUnderMount_UpdatesBackingFileAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("content");

        await root.GetFile("mounted/report.txt").UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true });

        Assert.True(backing.GetFile("report.txt").IsHidden);
    }

    [Fact]
    public async Task DeleteFileAsync_UnderMount_DeletesOnBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("content");

        await root.GetFile("mounted/report.txt").DeleteAsync();

        Assert.False(backing.GetFile("report.txt").Exists);
    }

    [Fact]
    public async Task DeleteDirectoryAsync_UnderMount_DeletesOnBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("archive/report.txt").WriteAllText("content");

        await root.GetDirectory("mounted/archive").DeleteAsync(true);

        Assert.False(backing.GetDirectory("archive").Exists);
    }

    #endregion

    #region Synchronous operations

    [Fact]
    public void UpdateMetadata_FileUnderMount_UpdatesBackingFile()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("content");

        root.GetFile("mounted/report.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true });

        Assert.True(backing.GetFile("report.txt").IsHidden);
    }

    [Fact]
    public void MoveDirectory_UnderMount_MovesOnBackingFileSystem()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("drafts/report.txt").WriteAllText("content");

        root.GetDirectory("mounted/drafts").Move(root.GetDirectory("mounted/final"));

        Assert.False(backing.GetDirectory("drafts").Exists);
        Assert.Equal("content", backing.GetFile("final/report.txt").ReadAllText());
    }

    [Fact]
    public void DeleteDirectory_UnderMount_DeletesOnBackingFileSystem()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("archive/report.txt").WriteAllText("content");

        root.GetDirectory("mounted/archive").Delete(true);

        Assert.False(backing.GetDirectory("archive").Exists);
    }

    [Fact]
    public void DeleteFile_UnderMount_DeletesOnBackingFileSystem()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("report.txt").WriteAllText("content");

        root.GetFile("mounted/report.txt").Delete();

        Assert.False(backing.GetFile("report.txt").Exists);
    }

    [Fact]
    public void GetLinks_RecursiveUnderMount_ListsNestedContent()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("archive/2026/report.txt").WriteAllText("content");

        var links = root.GetDirectory("mounted").GetLinks(recursive: true);

        Assert.Contains(links, x => x.FullName == "/mounted/archive/2026/report.txt");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLinks_BackingHandlesRecursion_KeepsTheRelativePathAsync(bool async)
    {
        var parent = new FileSystem(new PrefixFileSystemOperations { HandleRecursion = true }).GetDirectory("/reports");
        parent.GetFile("docs/2026/notes.txt").WriteAllText("content");

        var directory = Mount(parent).GetDirectory("mounted");
        var links = async
            ? await directory.GetLinksAsync("*", true)
            : directory.GetLinks("*", true);

        Assert.Equal(["/mounted/docs", "/mounted/docs/2026", "/mounted/docs/2026/notes.txt"], links.Select(x => x.FullName).Order());
        Assert.Equal("content", links.OfType<FileLink>().Single().ReadAllText());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GetLinks_BackingEntryAboveTheDirectory_IsSkippedAsync(bool async, bool recursive)
    {
        var backing = new FileSystem(new PrefixFileSystemOperations());
        backing.GetFile("/reports/january.txt").WriteAllText("january");
        backing.GetFile("/reports/../notes.txt").WriteAllText("notes");

        var directory = Mount(backing.GetDirectory("/reports")).GetDirectory("mounted");
        var links = async
            ? await directory.GetLinksAsync("*", recursive)
            : directory.GetLinks("*", recursive);

        Assert.Equal("/mounted/january.txt", Assert.Single(links).FullName);
    }

    [Theory]
    [InlineData("/missing", false)]
    [InlineData("/missing", true)]
    [InlineData("/mounted/missing", false)]
    [InlineData("/mounted/missing", true)]
    public async Task GetLinks_MissingDirectory_ReturnsNoEntriesAsync(string fullName, bool async)
    {
        var directory = Mount(MemoryFileSystem.CreateMemory()).FileSystem.GetDirectory(fullName);

        Assert.Empty(async ? await directory.GetLinksAsync() : directory.GetLinks());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetLinks_EntryAddedAfterTheLookup_ReturnsItsContentAsync(bool async)
    {
        var file = MemoryFileSystem.CreateMemory().GetFile("/notes.txt");
        file.WriteAllText("notes");
        var reports = new VirtualDirectory();
        var directory = new VirtualDirectory { Entries = { new VirtualDirectoryEntry(reports, "reports") } }.ToDirectory().GetDirectory("reports/2026");
        Assert.False(directory.Exists);

        reports.Entries.Add(new VirtualDirectoryEntry(new VirtualDirectory { Entries = { new VirtualDirectoryEntry(file, "notes.txt") } }, "2026"));

        Assert.Equal("/reports/2026/notes.txt", Assert.Single(async ? await directory.GetLinksAsync() : directory.GetLinks()).FullName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetFiles_FileAndDirectoryWithOneNameUnderMount_ListsTheDirectoryAsync(bool async)
    {
        var backing = new FileSystem(new PrefixFileSystemOperations());
        backing.GetFile("/reports/v1.2").WriteAllText("file");
        backing.GetFile("/reports/v1.2/summary.txt").WriteAllText("summary");
        var directory = Mount(backing.GetDirectory("/reports")).GetDirectory("mounted/v1.2");

        var file = Assert.Single(async ? await directory.GetFilesAsync() : directory.GetFiles());

        Assert.Equal("/mounted/v1.2/summary.txt", file.FullName);
        Assert.Equal("summary", file.ReadAllText());
    }

    [Fact]
    public void OpenFileStream_UnderMount_WritesToBackingFileSystem()
    {
        var (backing, root) = CreateMountedRoot();
        var file = root.GetFile("mounted/report.txt");

        using (var stream = file.OpenWrite())
            stream.Write("content"u8);

        Assert.Equal("content", backing.GetFile("report.txt").ReadAllText());
    }

    [Fact]
    public async Task OpenFileStreamAsync_UnderMount_WritesToBackingFileSystemAsync()
    {
        var (backing, root) = CreateMountedRoot();
        var file = root.GetFile("mounted/report.txt");

        using (var stream = await file.OpenWriteAsync())
            stream.Write("content"u8);

        Assert.Equal("content", backing.GetFile("report.txt").ReadAllText());
    }

    #endregion

    #region File versions

    [Fact]
    public void GetHistoryVersions_FileUnderMount_ListsBackingVersions()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var versions = root.GetFile("mounted/report.txt").GetHistoryVersions();

        Assert.Single(versions);
        Assert.Equal("first", versions[0].ReadAllText());
    }

    [Fact]
    public async Task GetHistoryVersionsAsync_FileUnderMount_ListsBackingVersionsAsync()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var versions = await root.GetFile("mounted/report.txt").GetHistoryVersionsAsync();

        Assert.Single(versions);
        Assert.Equal("first", await versions[0].ReadAllTextAsync());
    }

    [Fact]
    public void RefreshInfo_VersionUnderMount_ReloadsFromTheBackingHistory()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var version = root.GetFile("mounted/report.txt").GetHistoryVersions()[0];
        version.RefreshInfo();

        Assert.True(version.Exists);
        Assert.Equal(5, version.Length);
    }

    [Fact]
    public async Task RefreshInfoAsync_VersionUnderMount_ReloadsFromTheBackingHistoryAsync()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var version = root.GetFile("mounted/report.txt").GetHistoryVersions()[0];
        await version.RefreshInfoAsync();

        Assert.True(version.Exists);
        Assert.Equal(5, version.Length);
    }

    [Fact]
    public void RefreshInfo_RemovedVersion_ReportsItAsMissing()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var version = root.GetFile("mounted/report.txt").GetHistoryVersions()[0];
        version.Delete();
        version.RefreshInfo();

        Assert.False(version.Exists);
    }

    [Fact]
    public void DeleteVersion_FileUnderMount_RemovesItFromTheBackingHistory()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var virtualFile = root.GetFile("mounted/report.txt");
        virtualFile.GetHistoryVersions()[0].Delete();

        Assert.Empty(virtualFile.GetHistoryVersions());
    }

    [Fact]
    public void VersionAccess_FollowsTheBackingHistoryOperations()
    {
        var (backing, root) = CreateVersionedMountedRoot(out var operations);
        backing.GetFile("/report.txt").WriteAllText("first");
        backing.GetFile("/report.txt").WriteAllText("second");

        var version = root.GetFile("mounted/report.txt").GetHistoryVersions()[0];
        Assert.True(version.CanRead);
        Assert.True(version.CanWrite);

        operations.ReadAccess = false;
        operations.WriteAccess = false;

        Assert.False(version.CanRead);
        Assert.False(version.CanWrite);
    }

    #endregion

    #region Access

    [Fact]
    public void Access_FileUnderMount_FollowsTheBackingPermissions()
    {
        var backing = PermissionFileSystemOperations.CreateFileSystem(out var permissions);
        backing.GetFile("/report.txt").WriteAllText("content");
        var root = Mount(backing);

        var file = root.GetFile("mounted/report.txt");
        Assert.True(file.CanRead);
        Assert.True(file.CanWrite);

        permissions.ReadDenied.Add("/report.txt");
        permissions.WriteDenied.Add("/report.txt");
        file.RefreshInfo();

        Assert.False(file.CanRead);
        Assert.False(file.CanWrite);
    }

    [Fact]
    public void Access_DirectoryUnderMount_FollowsTheBackingPermissions()
    {
        var backing = PermissionFileSystemOperations.CreateFileSystem(out var permissions);
        backing.GetDirectory("/archive").Create();
        var root = Mount(backing);

        var directory = root.GetDirectory("mounted/archive");
        Assert.True(directory.CanRead);

        permissions.ReadDenied.Add("/archive");
        directory.RefreshInfo();

        Assert.False(directory.CanRead);
    }

    [Fact]
    public void Access_VirtualDirectory_IsAlwaysGranted()
    {
        var backing = PermissionFileSystemOperations.CreateFileSystem(out var permissions);
        permissions.ReadDenied.Add("/");
        var root = Mount(backing);

        Assert.True(root.CanRead);
    }

    #endregion

    #region Watcher

    [Fact]
    public void Watcher_FileCreatedUnderMount_RaisesCreatedForTheWatchedLink()
    {
        var (backing, root) = CreateMountedRoot();

        using var watcher = root.GetDirectory("mounted").CreateWatcher();
        var created = new List<FileSystemLinkChangeEventArgs>();
        watcher.Created += (_, e) => created.Add(e);

        backing.GetFile("/report.txt").WriteAllText("content");

        Assert.NotEmpty(created);
        Assert.All(created, x => Assert.Equal("/mounted", x.Link.FullName));
    }

    [Fact]
    public void Watcher_FileDeletedUnderMount_RaisesDeletedForTheWatchedLink()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("/report.txt").WriteAllText("content");

        using var watcher = root.GetDirectory("mounted").CreateWatcher();
        var deleted = new List<FileSystemLinkChangeEventArgs>();
        watcher.Deleted += (_, e) => deleted.Add(e);

        backing.GetFile("/report.txt").Delete();

        Assert.NotEmpty(deleted);
        Assert.All(deleted, x => Assert.Equal("/mounted", x.Link.FullName));
    }

    [Fact]
    public void Watcher_FileMovedUnderMount_RaisesMovedForTheWatchedLink()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("/draft.txt").WriteAllText("content");

        using var watcher = root.GetDirectory("mounted").CreateWatcher();
        var moved = new List<FileSystemLinkMoveEventArgs>();
        watcher.Moved += (_, e) => moved.Add(e);

        backing.GetFile("/draft.txt").Move(backing.GetFile("/final.txt"));

        Assert.NotEmpty(moved);
        Assert.All(moved, x => Assert.Equal("/mounted", x.Link.FullName));
    }

    #endregion

    #region Operations without direct access

    [Fact]
    public void MoveFile_UnderMount_MovesOnBackingFileSystem()
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("draft.txt").WriteAllText("content");

        root.GetFile("mounted/draft.txt").Move(root.GetFile("mounted/final.txt"));

        Assert.False(backing.GetFile("draft.txt").Exists);
        Assert.Equal("content", backing.GetFile("final.txt").ReadAllText());
    }

    [Fact]
    public void ReadFile_BackingWithoutDirectAccess_ReadsThroughTheReadOperation()
    {
        var backing = FailingFileSystemOperations.CreateFileSystem(out _);
        backing.GetFile("/report.txt").WriteAllText("content");
        var root = Mount(backing);

        Assert.Equal("content", root.GetFile("mounted/report.txt").ReadAllText());
    }

    [Fact]
    public async Task ReadFileAsync_BackingWithoutDirectAccess_ReadsThroughTheReadOperationAsync()
    {
        var backing = FailingFileSystemOperations.CreateFileSystem(out _);
        backing.GetFile("/report.txt").WriteAllText("content");
        var root = Mount(backing);

        Assert.Equal("content", await root.GetFile("mounted/report.txt").ReadAllTextAsync());
    }

    [Fact]
    public async Task DeleteVersionAsync_FileUnderMount_RemovesItFromTheBackingHistoryAsync()
    {
        var (backing, root) = CreateVersionedMountedRoot(out _);
        var file = backing.GetFile("/report.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");

        var virtualFile = root.GetFile("mounted/report.txt");
        await virtualFile.GetHistoryVersions()[0].DeleteAsync();

        Assert.Empty(virtualFile.GetHistoryVersions());
    }

    [Fact]
    public void Watcher_PureVirtualDirectory_UsesTheLocalWatcher()
    {
        var (_, root) = CreateMountedRoot();

        using var watcher = root.CreateWatcher();

        Assert.Same(root, watcher.Link);
    }

    #endregion

    #region Backing content after a change

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OntoExistingFileWithOverwrite_ReplacesItAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("/draft.txt").WriteAllText("draft");
        backing.GetFile("/notes.txt").WriteAllText("notes");

        var source = root.GetFile("mounted/draft.txt");
        var destination = root.GetFile("mounted/notes.txt");
        if (async)
            await source.MoveAsync(destination, true);
        else
            source.Move(destination, true);

        Assert.Equal("draft", backing.GetFile("/notes.txt").ReadAllText());
        Assert.False(backing.GetFile("/draft.txt").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteFailsUnderMount_KeepsBothFilesAsync(bool async)
    {
        var backing = FailingFileSystemOperations.CreateFileSystem(out var operations);
        backing.GetFile("/draft.txt").WriteAllText("draft");
        backing.GetFile("/notes.txt").WriteAllText("notes");
        var root = Mount(backing);
        var source = root.GetFile("mounted/draft.txt");
        var destination = root.GetFile("mounted/notes.txt");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveFile;

        await Assert.ThrowsAsync<IOException>(() => async ? source.MoveAsync(destination, true) : Task.Run(() => source.Move(destination, true)));

        Assert.Equal("notes", backing.GetFile("/notes.txt").ReadAllText());
        Assert.Equal("draft", backing.GetFile("/draft.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OntoDirectoryCreatedAfterTheLookup_ThrowsIOExceptionAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        var source = root.GetDirectory("mounted/draft");
        var destination = root.GetDirectory("mounted/2026");
        Assert.False(destination.Exists);

        backing.GetFile("/draft/report.txt").WriteAllText("draft");
        backing.GetFile("/2026/january.txt").WriteAllText("january");

        await Assert.ThrowsAsync<IOException>(() => async ? source.MoveAsync(destination) : Task.Run(() => source.Move(destination)));

        Assert.Equal("january", backing.GetFile("/2026/january.txt").ReadAllText());
        Assert.Equal("draft", backing.GetFile("/draft/report.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_ThenWriteThroughTheSameLink_CreatesTheFileAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        var file = root.GetFile("mounted/notes.txt");
        file.WriteAllText("notes");

        if (async)
        {
            await file.DeleteAsync();
            await file.WriteAllTextAsync("changed");
        }
        else
        {
            file.Delete();
            file.WriteAllText("changed");
        }

        Assert.Equal("changed", backing.GetFile("/notes.txt").ReadAllText());
    }

    [Fact]
    public void Delete_ThenCreateThroughTheSameLink_CreatesTheDirectory()
    {
        var (backing, root) = CreateMountedRoot();
        var directory = root.GetDirectory("mounted/reports");
        directory.Create();

        directory.Delete();
        directory.Create();

        Assert.True(backing.GetDirectory("/reports").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_ThenCreateThroughTheSourceLinks_CreatesThemAgainAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        var file = root.GetFile("mounted/notes.txt");
        file.WriteAllText("notes");
        var directory = root.GetDirectory("mounted/reports");
        directory.Create();
        var movedFile = root.GetFile("mounted/summary.txt");
        var movedDirectory = root.GetDirectory("mounted/archive");

        if (async)
        {
            await file.MoveAsync(movedFile);
            await file.WriteAllTextAsync("changed");
            await directory.MoveAsync(movedDirectory);
            await directory.CreateAsync();
        }
        else
        {
            file.Move(movedFile);
            file.WriteAllText("changed");
            directory.Move(movedDirectory);
            directory.Create();
        }

        Assert.Equal("changed", backing.GetFile("/notes.txt").ReadAllText());
        Assert.Equal("notes", movedFile.ReadAllText());
        Assert.True(backing.GetDirectory("/reports").Exists);
        Assert.True(movedDirectory.Exists);
    }

    #endregion

    #region Mount boundary

    [Fact]
    public void GetLinkInfo_NameWithoutLeadingSeparator_ResolvesAgainstTheRoot()
    {
        var backing = MemoryFileSystem.CreateMemory();
        backing.GetFile("file.txt").WriteAllText("hello");

        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing.GetDirectory("/"), "mounted") }
        };
        var operations = virtualDirectory.ToDirectory().FileSystem.ReadOperations;

        Assert.NotNull(operations.GetLinkInfo("mounted/file.txt"));
        Assert.Null(operations.GetLinkInfo("xmounted/file.txt"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetDirectory_NameWithoutLeadingSeparator_BelongsToTheRootAsync(bool async)
    {
        var (_, root) = CreateMountedRoot();
        var fileSystem = root.FileSystem;

        var directory = async ? await fileSystem.GetDirectoryAsync("mounted") : fileSystem.GetDirectory("mounted");
        var existing = async ? await fileSystem.GetExistingAsync("mounted") : fileSystem.GetExisting("mounted");

        Assert.True(fileSystem.Features.HasFlag(FileSystemFeatures.RootedPaths));
        Assert.Equal(root, fileSystem.Root);
        Assert.Equal("/mounted", directory.FullName);
        Assert.Equal(directory, existing);
        Assert.Equal(root, directory.Parent);
        Assert.Equal(root, existing!.Parent);
    }

    [Theory]
    [InlineData("/mounted/.")]
    public void Delete_AnotherSpellingOfTheMountedDirectory_KeepsIt(string fullName)
    {
        var directory = MemoryFileSystem.CreateMemory().GetDirectory("/reports");
        directory.GetFile("notes.txt").WriteAllText("notes");

        Record.Exception(() => Mount(directory).FileSystem.GetDirectory(fullName).Delete(true));

        Assert.Equal("notes", directory.GetFile("notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData("/MOUNTED/Docs/notes.txt", "/mounted", "Docs/notes.txt", true)]
    [InlineData("/mounted/Docs/notes.txt", "/mounted/docs", "notes.txt", false)]
    public void GetRelativeNameTo_LetterCase_FollowsTheMountedStorage(string fullName, string parentFullName, string expected, bool caseSensitiveResult)
    {
        var memoryRoot = Mount(MemoryFileSystem.CreateMemory());

        Assert.Equal(caseSensitiveResult ? expected : null, GetRelativeName(memoryRoot));

        string? GetRelativeName(DirectoryLink root) => root.FileSystem.GetFile(fullName).GetRelativeNameTo(root.FileSystem.GetDirectory(parentFullName));
    }

    [Theory]
    [InlineData("/ARCHIVE/mounted/notes.txt", "mounted/notes.txt")]
    [InlineData("/ARCHIVE/missing.txt", "missing.txt")]
    public void GetRelativeNameTo_LetterCaseOfNestedVirtualDirectory_IsIgnored(string fullName, string expected)
    {
        var archive = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(MemoryFileSystem.CreateMemory().GetDirectory("/"), "mounted") }
        };
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(archive, "archive") }
        };
        var fileSystem = virtualDirectory.ToDirectory().FileSystem;

        Assert.Equal(expected, fileSystem.GetFile(fullName).GetRelativeNameTo(fileSystem.GetDirectory("/archive")));
    }

    [Theory]
    [InlineData("mounted/../notes.txt")]
    [InlineData("mounted/docs/../../notes.txt")]
    [InlineData("/mounted\\..\\notes.txt")]
    public void ParentSegment_MountedDirectory_StaysInsideTheMount(string fullName)
    {
        var parent = MemoryFileSystem.CreateMemory().GetDirectory("/");
        parent.GetFile("notes.txt").WriteAllText("outside");
        parent.GetDirectory("inside/docs").Create();

        var root = Mount(parent.GetDirectory("inside"));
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
    [InlineData("mounted/../notes.txt")]
    [InlineData("mounted/docs/../../notes.txt")]
    public async Task GetExistingAsync_ParentSegmentOfMountedDirectory_StaysInsideTheMountAsync(string fullName)
    {
        var parent = MemoryFileSystem.CreateMemory().GetDirectory("/");
        parent.GetFile("notes.txt").WriteAllText("outside");
        parent.GetDirectory("inside/docs").Create();
        var root = Mount(parent.GetDirectory("inside"));

        var file = await root.FileSystem.GetFileAsync(fullName);
        var directory = await root.FileSystem.GetDirectoryAsync(fullName);

        Assert.Null(await root.FileSystem.GetExistingAsync(fullName));
        Assert.Null(await root.GetExistingLinkAsync(fullName));
        Assert.False(file.Exists);
        Assert.False(directory.Exists);
        Assert.Equal("/notes.txt", file.FullName);
        Assert.Equal("/notes.txt", directory.FullName);

        await Record.ExceptionAsync(() => file.WriteAllTextAsync("changed"));
        Assert.Equal("outside", parent.GetFile("notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_LinkThatNamesAnotherTypeUnderMount_ThrowsIOExceptionAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("/archive/2025.txt").WriteAllText("2025");
        var file = root.GetFile("mounted/archive");
        var directory = root.GetDirectory("mounted/archive/2025.txt");

        await Assert.ThrowsAsync<IOException>(() => async ? file.DeleteAsync() : Task.Run(file.Delete));
        await Assert.ThrowsAsync<IOException>(() => async ? directory.DeleteAsync(true) : Task.Run(() => directory.Delete(true)));

        Assert.Equal("2025", backing.GetFile("/archive/2025.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_NotEmptyDirectoryWithoutRecursive_ThrowsIOExceptionAsync(bool async)
    {
        var (backing, root) = CreateMountedRoot();
        backing.GetFile("/archive/report.txt").WriteAllText("content");
        var directory = root.GetDirectory("mounted/archive");

        await Assert.ThrowsAsync<IOException>(() => async ? directory.DeleteAsync() : Task.Run(() => directory.Delete()));

        Assert.Equal("content", backing.GetFile("/archive/report.txt").ReadAllText());
    }

    #endregion

    #region Helpers

    private static (FileSystem Backing, DirectoryLink Root) CreateMountedRoot()
    {
        var backing = MemoryFileSystem.CreateMemory();
        return (backing, Mount(backing));
    }
    private static (FileSystem Backing, DirectoryLink Root) CreateVersionedMountedRoot(out VersioningFileSystemOperations operations)
    {
        var backing = VersioningFileSystemOperations.CreateFileSystem(out operations);
        return (backing, Mount(backing));
    }
    private static DirectoryLink Mount(FileSystem backing) => Mount(backing.GetDirectory("/"));
    private static DirectoryLink Mount(DirectoryLink backing)
    {
        var virtualDirectory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry(backing, "mounted") }
        };
        return virtualDirectory.ToDirectory();
    }

    #endregion
}
