using TagBites.IO.Operations;
using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemExtensions))]
public class TransferTests() : TransferTestBase(MemoryFileSystem.CreateMemory())
{
    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MissingSourceDirectory_KeepsTheDestinationAsync(string operation, bool async)
    {
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/report");
        var destination = CreateDirectory("/reports", ("summary.txt", "summary"));

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, source, destination));
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, Mount(source).FileSystem.GetDirectory("/missing"), destination));

        Assert.Equal(["summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MissingSourceFile_ThrowsFileNotFoundExceptionAsync(string operation, bool async)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("/notes.txt").WriteAllText("notes");

        await Assert.ThrowsAsync<FileNotFoundException>(() => TransferAsync(operation, async, fileSystem.GetFile("/summary.txt"), fileSystem.GetFile("/summary.txt")));
        await Assert.ThrowsAsync<FileNotFoundException>(() => TransferAsync(operation, async, fileSystem.GetFile("/summary.txt"), fileSystem.GetFile("/notes.txt")));

        Assert.Equal("notes", fileSystem.GetFile("/notes.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceNamesAnotherResource_KeepsTheDestinationAsync(string operation, bool async)
    {
        var directory = CreateDirectory("/incoming", ("summary.txt", "summary"), ("archive/2025.txt", "2025"));
        var destination = CreateDirectory("/reports", ("notes.txt", "notes"), ("archive/2024.txt", "2024"));

        foreach (var source in new[] { directory, Mount(directory) })
        {
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, source.GetDirectory("summary.txt"), destination));
            await Assert.ThrowsAsync<FileNotFoundException>(() => TransferAsync(operation, async, source.GetFile("archive"), destination.GetFile("notes.txt")));
            await Assert.ThrowsAnyAsync<IOException>(() => TransferAsync(operation, async, source.GetFile("archive"), destination.GetFile("archive")));
        }

        Assert.Equal(["archive/2024.txt=2024", "notes.txt=notes"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MissingFile_KeepsTheDirectoryWithTheSameNameAsync(bool async)
    {
        var source = CreateDirectory("/incoming").GetFile("archive");
        var destination = CreateDirectory("/reports", ("archive/january.txt", "january"));

        await Assert.ThrowsAsync<FileNotFoundException>(() => TransferAsync(nameof(FileSystemExtensions.SyncWith), async, source, destination.GetFile("archive")));

        Assert.Equal(["archive/january.txt=january"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceChangedAfterTheLinkWasRead_UsesTheCurrentStateAsync(string operation, bool async)
    {
        var source = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports", ("summary.txt", "summary"));

        Assert.True(source.Exists);
        source.FileSystem.GetDirectory("/incoming").Delete(true);
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, source, destination));
        Assert.Equal(["summary.txt=summary"], GetContent(destination));

        Assert.False(source.Exists);
        source.FileSystem.GetDirectory("/incoming").Create();
        await TransferAsync(operation, async, source, destination.GetDirectory("empty"));
        Assert.True(destination.FileSystem.GetDirectory("/reports/empty").Exists);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceThatCannotBeListed_KeepsTheDestinationAsync(string operation, bool async)
    {
        var operations = new PrefixFileSystemOperations { DeniesListing = true };
        var source = new FileSystem(operations).GetDirectory("/incoming");
        source.GetFile("summary.txt").WriteAllText("summary");
        var destination = CreateDirectory("/reports", ("notes.txt", "notes"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => TransferAsync(operation, async, source, destination));

        Assert.Equal(["notes.txt=notes"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MountedSourceThatCannotBeListed_KeepsTheDestinationAsync(string operation, bool async)
    {
        var storage = new FileSystem(new PrefixFileSystemOperations { DeniesListing = true });
        storage.GetFile("/incoming/summary.txt").WriteAllText("summary");
        var destination = CreateDirectory("/reports", ("notes.txt", "notes"));

        foreach (var source in new[] { Mount(storage.GetDirectory("/incoming")), Mount(storage.GetDirectory("/")).GetDirectory("incoming") })
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => TransferAsync(operation, async, source, destination));

        Assert.Equal(["notes.txt=notes"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task DestinationInsideTheSource_ThrowsIOExceptionAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("archive/2025.txt", "2025"));

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, source.GetDirectory("archive")));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, source.GetDirectory("backup/2026")));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, Mount(source), source.GetDirectory("archive")));

        Assert.Equal(["archive/2025.txt=2025", "summary.txt=summary"], GetContent(source));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceInsideTheDestination_ThrowsIOExceptionAsync(string operation, bool async)
    {
        var destination = CreateDirectory("/reports", ("summary.txt", "summary"), ("archive/2025.txt", "2025"));

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, destination.GetDirectory("archive"), destination));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, Mount(destination.GetDirectory("archive")), destination));

        Assert.Equal(["archive/2025.txt=2025", "summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task NestedDirectoryInAnotherSpelling_ThrowsIOExceptionAsync(string operation, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" });
        var file = fileSystem.GetFile("/home/reports/2026/summary.txt");
        file.WriteAllText("summary");

        foreach (var (name, nestedName) in new[] { ("reports", "/home/reports/2026"), ("/home/reports", "reports/2026"), ("archive/../reports", "reports/2026"), ("/home/./reports", "./reports/2026"), (".", "reports/2026") })
            await CheckNestedAsync(operation, async, fileSystem.GetDirectory(name), fileSystem.GetDirectory(nestedName));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SiblingNamedWithParentSegment_IsTransferredAsync(string operation, bool async)
    {
        var parent = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" }).GetDirectory("/home");
        parent.GetFile("reports/summary.txt").WriteAllText("summary");

        await TransferAsync(operation, async, parent.GetDirectory("reports"), parent.GetDirectory("reports/../archive"));

        Assert.Equal("summary", parent.GetFile("archive/summary.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task NestedDirectoryInAnotherLetterCase_FollowsTheStorageAsync(string operation, bool async)
    {
        foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            var fileSystem = new FileSystem(new PrefixFileSystemOperations(comparison) { Features = FileSystemOperationsFeatures.RootedPaths });
            var source = fileSystem.GetDirectory("/Reports/2026");
            source.GetFile("summary.txt").WriteAllText("summary");

            if (comparison == StringComparison.Ordinal)
            {
                await TransferAsync(operation, async, source, fileSystem.GetDirectory("/reports"));
                Assert.Equal("summary", fileSystem.GetFile("/reports/summary.txt").ReadAllText());

                await TransferAsync(operation, async, fileSystem.GetDirectory("/reports"), fileSystem.GetDirectory("/REPORTS/archive"));
                Assert.Equal("summary", fileSystem.GetFile("/REPORTS/archive/summary.txt").ReadAllText());
            }
            else
            {
                await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, fileSystem.GetDirectory("/reports")));
                await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, fileSystem.GetDirectory("/reports"), source).WaitAsync(s_hangTimeout));
                Assert.Equal("summary", source.GetFile("summary.txt").ReadAllText());
            }
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task DirectoryNamedLikeTheSource_MergedIntoTheParent_KeepsTheContentAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/projects", ("reports/reports/reports/summary.txt", "first"), ("reports/reports/summary.txt", "second"), ("reports/summary.txt", "third"));

        await Assert.ThrowsAsync<IOException>(() => MergeAsync(operation, async, storage.GetDirectory("reports"), storage));

        Assert.Equal(["first", "second", "third"], GetContent(storage).Select(x => x.Split('=')[1]).Distinct().Order());
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Directory_MergedIntoTheParent_IsTransferredAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/projects", ("reports/2025/summary.txt", "new"), ("reports/notes.txt", "notes"), ("2025/summary.txt", "old"));

        await MergeAsync(operation, async, storage.GetDirectory("reports"), storage);

        Assert.Equal("new", storage.GetFile("2025/summary.txt").ReadAllText());
        Assert.Equal("notes", storage.GetFile("notes.txt").ReadAllText());
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), storage.GetFile("reports/notes.txt").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_NestedDirectoryOnIgnoredPath_SynchronizesAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("backup/stale.txt", "stale"));

        await SyncAsync(async, source, source.GetDirectory("backup"), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/reports/backup"]);
        Assert.Equal(["backup/summary.txt=summary", "summary.txt=summary"], GetContent(source));

        source.GetFile("incoming/2026/summary.txt").WriteAllText("incoming");
        await SyncAsync(async, source.GetDirectory("incoming/2026"), source, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/reports/incoming"]);
        Assert.Equal(["incoming/2026/summary.txt=incoming", "summary.txt=incoming"], GetContent(source));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source.GetDirectory("incoming/2026"), source, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/reports"]));
        Assert.Equal(["incoming/2026/summary.txt=incoming", "summary.txt=incoming"], GetContent(source));
    }

    [Theory]
    [InlineData("/home/reports/incoming", "reports", false)]
    [InlineData("/home/reports/incoming", "reports", true)]
    [InlineData("reports/incoming/2026", "/home/reports", false)]
    [InlineData("reports/incoming/2026", "/home/reports", true)]
    public async Task SyncWith_NestedDirectoryOnIgnoredPathOfServer_SynchronizesAsync(string sourceName, string destinationName, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" });
        var source = fileSystem.GetDirectory(sourceName);
        var destination = fileSystem.GetDirectory(destinationName);

        foreach (var directory in new[] { source, Mount(source) })
        {
            source.GetFile("summary.txt").WriteAllText("summary");
            destination.GetFile("stale.txt").WriteAllText("stale");

            await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, directory, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []));
            await SyncAsync(async, directory, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [destinationName + "/incoming"]);

            Assert.Equal("summary", source.GetFile("summary.txt").ReadAllText());
            Assert.Equal("summary", destination.GetFile("summary.txt").ReadAllText());
            Assert.False(fileSystem.GetFile(destinationName + "/stale.txt").Exists);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_FileReplacesTheDirectoryThatHoldsIt_ThrowsIOExceptionAsync(bool async)
    {
        var directory = CreateDirectory("/reports", ("summary.txt/summary.txt", "summary"));
        var source = directory.GetFile("summary.txt/summary.txt");
        var destination = directory.GetFile("summary.txt");

        await Assert.ThrowsAsync<IOException>(() => async
            ? source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay)
            : Task.Run(() => source.SyncWith(destination, FileSystemSynchronizeMode.OneWay)));

        Assert.Equal(["summary.txt/summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MountedDirectoryOfTheSource_IsNotTheDestinationAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/reports", ("january.txt", "january"), ("2025/summary.txt", "summary"));
        var deep = new VirtualDirectory { Entries = { new VirtualDirectoryEntry(new VirtualDirectory { Entries = { new VirtualDirectoryEntry(storage, "mounted") } }, "archive") } }.ToDirectory();

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, storage, Mount(storage).GetDirectory("january.txt")).WaitAsync(s_hangTimeout));

        foreach (var source in new[] { Mount(storage).Parent!, deep, deep.GetDirectory("archive") })
        {
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, storage).WaitAsync(s_hangTimeout));
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, storage.GetDirectory("backup")).WaitAsync(s_hangTimeout));
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, storage.GetDirectory("2025")).WaitAsync(s_hangTimeout));
            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, MountBelow("reports", source), storage.Parent!).WaitAsync(s_hangTimeout));

            if (operation != nameof(FileSystemExtensions.Move))
            {
                var copy = CreateDirectory("/copy");
                await TransferAsync(operation, async, source, copy);
                Assert.Equal(2, GetContent(copy).Length);
            }
        }

        Assert.Equal(["2025/summary.txt=summary", "january.txt=january"], GetContent(storage));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MountedDirectoryOfTheDestination_IsNotInsideTheSourceAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/reports", ("2025/january.txt", "january"), ("2025/archive/2024.txt", "2024"));

        foreach (var name in new[] { "2025/archive", "2025/archive/missing" })
            foreach (var destination in new[] { Mount(("2025", storage.GetDirectory(name))), MountBelow("reports", Mount(("2025", storage.GetDirectory(name)))) })
            {
                var source = destination.GetLinks().Single().Name == "reports" ? storage.Parent! : storage;
                await Assert.ThrowsAsync<IOException>(() => MergeAsync(operation, async, source, destination).WaitAsync(s_hangTimeout));
            }

        Assert.Equal(["2025/archive/2024.txt=2024", "2025/january.txt=january"], GetContent(storage));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task DestinationHoldsTheMountedDirectory_KeepsTheContentAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/reports", ("2025/summary.txt", "summary"), ("january.txt", "january"));
        var source = Mount(storage.GetDirectory("2025")).Parent!;

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, storage));

        Assert.Equal("summary", storage.GetFile("2025/summary.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountedDirectoryOfTheDestinationHoldsTheSource_ThrowsIOExceptionAsync(bool async)
    {
        var storage = CreateDirectory("/reports", ("incoming/january.txt", "january"), ("settings.json", "settings"), ("summary.txt", "summary"));
        var mounted = Mount(storage).Parent!;

        foreach (var source in new[] { storage, storage.GetDirectory("incoming") })
            foreach (var (destination, ignoredPath) in new[] { (mounted, "/mounted/settings.json"), (MountBelow("archive", mounted), "/archive/mounted/settings.json") })
            {
                await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [ignoredPath]));
                Assert.Equal(["incoming/january.txt=january", "settings.json=settings", "summary.txt=summary"], GetContent(storage));
            }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountedDirectoryOfTheDestinationHoldsItsSource_ChangesNothingAsync(bool async)
    {
        var storage = CreateDirectory("/reports", ("2025/january/summary.txt", "january"), ("archive/2024.txt", "2024"));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, storage, Mount(("2025", storage)), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/reports/archive"]));

        Assert.Equal(["2025/january/summary.txt=january", "archive/2024.txt=2024"], GetContent(storage));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountReplacedByAnotherType_ThrowsIOExceptionAsync(bool async)
    {
        var storage = CreateDirectory("/reports", ("notes", "notes"), ("summary/january.txt", "january"), ("draft.txt", "draft"));
        var fileInDirectory = MountBelow("notes", new VirtualDirectory { Entries = { new VirtualDirectoryEntry(storage.GetFile("notes"), "copy") } }.ToDirectory());
        var fileInsteadOfDirectory = new VirtualDirectory { Entries = { new VirtualDirectoryEntry(storage.GetDirectory("summary"), "copy"), new VirtualDirectoryEntry(storage.GetFile("draft.txt"), "summary") } }.ToDirectory();

        foreach (var source in new[] { fileInDirectory, fileInsteadOfDirectory })
            await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, storage, FileSystemSynchronizeMode.OneWay, []));

        Assert.Equal(["draft.txt=draft", "notes=notes", "summary/january.txt=january"], GetContent(storage));
    }

    [Theory]
    [InlineData(FileSystemSynchronizeMode.OneWay, false)]
    [InlineData(FileSystemSynchronizeMode.OneWay, true)]
    [InlineData(FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, false)]
    [InlineData(FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, true)]
    public async Task SyncWith_MountsSwapNames_ThrowsIOExceptionAsync(FileSystemSynchronizeMode mode, bool async)
    {
        var directories = CreateDirectory("/reports", ("2024/summary.txt", "first"), ("2025/summary.txt", "second"));
        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, Mount(("2024", directories.GetDirectory("2025")), ("2025", directories.GetDirectory("2024"))), directories, mode, []));
        Assert.Equal(["2024/summary.txt=first", "2025/summary.txt=second"], GetContent(directories));

        var files = CreateDirectory("/reports", ("january.txt", "january"), ("february.txt", "february"));
        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, Mount(("january.txt", files.GetFile("february.txt")), ("february.txt", files.GetFile("january.txt"))), files, mode, []));
        Assert.Equal(["february.txt=february", "january.txt=january"], GetContent(files));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountedDirectoryHoldsRemovedFile_ThrowsIOExceptionAsync(bool async)
    {
        var storage = CreateDirectory("/reports", ("archive/2025.txt", "2025"), ("summary.txt", "summary"));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, Mount(("archive", storage)), storage, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/archive/archive"]));

        Assert.Equal(["archive/2025.txt=2025", "summary.txt=summary"], GetContent(storage));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountedDirectoryAlreadyTransferred_IsReplacedAsync(bool async)
    {
        var storage = CreateDirectory("/backups", ("current/summary.txt", "current"), ("previous/summary.txt", "previous version"), ("removed/summary.txt", "removed"));
        var source = Mount(("previous", storage.GetDirectory("current")), ("removed", storage.GetDirectory("previous")));

        await SyncAsync(async, source, storage, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/backups/current"]);

        Assert.Equal(["current/summary.txt=current", "previous/summary.txt=current", "removed/summary.txt=previous version"], GetContent(storage));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MountedDirectoryWithSkippedFile_KeepsTheFileAsync(bool async)
    {
        var fileSystem = new FileSystem(new FailingReadOperations(MemoryFileSystem.CreateMemory(), "/backups/previous/summary.txt"));
        var storage = fileSystem.GetDirectory("/backups");
        storage.GetFile("current/notes.txt").WriteAllText("notes");
        storage.GetFile("previous/summary.txt").WriteAllText("summary");
        var source = Mount(("previous", storage.GetDirectory("current")), ("removed", storage.GetDirectory("previous")));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, storage, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/backups/current"], (_, _, _, _) => FileSystemExceptionResolveMode.Skip));

        Assert.True(storage.GetFile("previous/summary.txt").Exists);
    }

    [Theory]
    [InlineData("/backups/removed", false)]
    [InlineData("/backups/removed", true)]
    [InlineData("/backups/removed/summary.txt", false)]
    [InlineData("/backups/removed/summary.txt", true)]
    public async Task SyncWith_MountedDirectoryWithIgnoredDestination_KeepsTheFileAsync(string ignoredPath, bool async)
    {
        var storage = CreateDirectory("/backups", ("current/notes.txt", "notes"), ("previous/summary.txt", "summary"));
        var source = Mount(("previous", storage.GetDirectory("current")), ("removed", storage.GetDirectory("previous")));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, storage, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/backups/current", ignoredPath]));

        Assert.Equal("summary", storage.GetFile("previous/summary.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task MissingMountedDirectory_Overwrite_KeepsTheDestinationAsync(string operation, bool async)
    {
        var storage = CreateDirectory("/incoming", ("notes.txt", "notes"));
        var destination = CreateDirectory("/reports", ("archive/january.txt", "january"), ("summary.txt", "summary"));
        var mounted = Mount(("notes", storage), ("archive", storage.GetDirectory("2025")));

        foreach (var source in new[] { mounted, mounted.GetDirectory("archive"), MountBelow("reports", mounted) })
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, source, destination));

        Assert.Equal(["archive/january.txt=january", "summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task EmptyMountedPrefix_GivesTheSameResultAsTheStorageAsync(string operation, bool async)
    {
        var storage = new FileSystem(new PrefixFileSystemOperations());
        storage.GetFile("/notes.txt").WriteAllText("notes");
        var expected = CreateDirectory("/backup", ("summary.txt", "summary"));
        await TransferAsync(operation, async, storage.GetDirectory("/reports"), expected);

        foreach (var source in new[] { Mount(storage.GetDirectory("/reports")), Mount(storage.GetDirectory("/")).GetDirectory("reports") })
        {
            var destination = CreateDirectory("/backup", ("summary.txt", "summary"));
            await TransferAsync(operation, async, source, destination);

            Assert.Equal(GetContent(expected), GetContent(destination));
        }
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MountedFileOfPrefixStorage_UsedAsDirectory_KeepsTheDestinationAsync(string operation, bool async)
    {
        var storage = new FileSystem(new PrefixFileSystemOperations());
        storage.GetFile("/notes.txt").WriteAllText("notes");
        var destination = CreateDirectory("/backup", ("summary.txt", "summary"));

        foreach (var source in new[] { Mount(storage.GetDirectory("/notes.txt")), Mount(storage.GetDirectory("/")).GetDirectory("notes.txt"), Mount(("notes.txt", storage.GetFile("/notes.txt"))).GetDirectory("notes.txt") })
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(operation, async, source, destination));

        Assert.Equal(["summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_MissingMountedDirectory_KeepsTheDestinationAsync(bool async)
    {
        var storage = CreateDirectory("/incoming", ("notes.txt", "notes"), ("archive/2025.txt", "2025"));
        var destination = CreateDirectory("/reports", ("summary.txt", "summary"), ("mounted/january.txt", "january"));
        var deleted = storage.GetDirectory("archive");
        Assert.True(deleted.Exists);
        storage.GetDirectory("archive").Delete(true);

        foreach (var directory in new[] { storage.GetDirectory("2026"), storage.GetDirectory("notes.txt"), deleted })
        {
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() => SyncAsync(async, Mount(directory), destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []));
            await Assert.ThrowsAsync<DirectoryNotFoundException>(() => SyncAsync(async, Mount(directory).Parent!, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ["/reports/summary.txt"]));
            Assert.Equal(["mounted/january.txt=january", "summary.txt=summary"], GetContent(destination));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_DirectoryNameChangedByTheConflict_ResolvesTheConflictOnceAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));
        var destination = CreateDirectory("/reports", ("stale.txt", "stale"), ("2026/stale.txt", "stale"));
        var conflicts = new List<string>();

        FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to)
        {
            conflicts.Add(to.FullName);
            return conflicts.Count == 1 ? FileSystemConflictResolveMode.ChangeSourceName : FileSystemConflictResolveMode.Overwrite;
        }

        if (async)
            await source.MoveAsync(destination, Resolve);
        else
            source.Move(destination, Resolve);

        Assert.Equal(["/reports"], conflicts);
        Assert.Equal(["2026/stale.txt=stale", "stale.txt=stale"], GetContent(destination));
        Assert.Equal(["2026/january.txt=january", "summary.txt=summary"], GetContent(destination.FileSystem.GetDirectory("/reports 2")));
        Assert.False(source.Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SkippedConflict_KeepsTheSourceAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"), ("2026/february.txt", "february"));
        var destination = CreateDirectory("/reports", ("2026/january.txt", "other"));
        var moved = 0;
        source.FileSystem.Moved += (_, _) => moved++;

        static FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to) => from is DirectoryLink ? FileSystemConflictResolveMode.MergeDirectories : FileSystemConflictResolveMode.Skip;

        if (async)
            await source.MoveAsync(destination, Resolve);
        else
            source.Move(destination, Resolve);

        Assert.Equal(["2026/january.txt=january"], GetContent(source));
        Assert.Equal(["2026/february.txt=february", "2026/january.txt=other", "summary.txt=summary"], GetContent(destination));
        Assert.Equal(2, moved);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SkippedDirectory_KeepsOnlyThatDirectoryAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("2024/december.txt", "december"), ("2025/january.txt", "january"), ("2026/february.txt", "february"));
        var destination = CreateDirectory("/reports", ("2025/notes.txt", "notes"));

        static FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to) => from.Name == "2025" ? FileSystemConflictResolveMode.Skip : FileSystemConflictResolveMode.MergeDirectories;

        if (async)
            await source.MoveAsync(destination, Resolve);
        else
            source.Move(destination, Resolve);

        Assert.Equal(["2025"], source.GetLinks().Select(x => x.Name));
        Assert.Equal(["2025/january.txt=january"], GetContent(source));
        Assert.Equal(["2024/december.txt=december", "2025/notes.txt=notes", "2026/february.txt=february"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SkippedWrite_KeepsTheSourceAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"));
        var destination = FailingFileSystemOperations.CreateFileSystem(out var operations).GetDirectory("/reports");
        operations.Failing = FailingFileSystemOperations.FailingOperation.WriteFile;

        static FileSystemExceptionResolveMode Skip(IFileSystemLink from, IFileSystemLink to, Exception exception, int attempt) => FileSystemExceptionResolveMode.Skip;

        if (async)
        {
            await source.MoveAsync(destination, true, Skip);
            await source.GetFile("summary.txt").MoveAsync(destination.GetFile("summary.txt"), true, Skip);
        }
        else
        {
            source.Move(destination, true, Skip);
            source.GetFile("summary.txt").Move(destination.GetFile("summary.txt"), true, Skip);
        }

        Assert.Equal(["summary.txt=summary"], GetContent(source));
        Assert.Empty(GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_SkippedWrite_ContinuesWithTheOtherFilesAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("draft.txt", "draft"), ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports");
        var failing = source.GetFile("draft.txt").FullName;

        await SyncAsync(async, new FileSystem(new FailingReadOperations(source.FileSystem, failing)).GetDirectory("/reports"), destination, FileSystemSynchronizeMode.OneWay, [],
            (_, _, _, _) => FileSystemExceptionResolveMode.Skip);

        Assert.Equal(["summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_SkippedWrite_KeepsTheLastWriteTimeOfTheDestinationAsync(bool async)
    {
        var lastWriteTime = new DateTime(2025, 12, 31, 8, 30, 0);
        var destination = FailingFileSystemOperations.CreateFileSystem(out var operations).GetDirectory("/reports");
        destination.GetFile("summary.txt").WriteAllText("draft");
        destination.GetFile("summary.txt").UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = lastWriteTime });
        operations.Failing = FailingFileSystemOperations.FailingOperation.WriteFile;

        await SyncAsync(async, CreateDirectory("/incoming", ("summary.txt", "summary")), destination, FileSystemSynchronizeMode.OneWay, [], (_, _, _, _) => FileSystemExceptionResolveMode.Skip);

        Assert.Equal(["summary.txt=draft"], GetContent(destination));
        Assert.Equal(lastWriteTime, destination.GetFile("summary.txt").ModifyTime);
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task RetryAfterFailedWrite_WritesTheWholeContentAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary")).GetFile("summary.txt");
        var destination = CreateDirectory("/archive").GetFile("summary.txt");
        var attempts = new List<int>();
        destination.FileSystem.Created += (_, _) => throw new IOException("The connection is lost.");

        FileSystemExceptionResolveMode Retry(IFileSystemLink from, IFileSystemLink to, Exception exception, int attempt)
        {
            attempts.Add(attempt);
            return attempt == 1 ? FileSystemExceptionResolveMode.Retry : FileSystemExceptionResolveMode.Error;
        }

        await ((operation, async) switch
        {
            (nameof(FileSystemExtensions.Copy), true) => source.CopyAsync(destination, true, Retry),
            (nameof(FileSystemExtensions.Copy), false) => Task.Run(() => source.Copy(destination, true, Retry)),
            (_, true) => source.MoveAsync(destination, true, Retry),
            _ => Task.Run(() => source.Move(destination, true, Retry))
        });

        Assert.Equal(1, Assert.Single(attempts));
        Assert.Equal("summary", destination.FileSystem.GetFile("/archive/summary.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceEndsBeforeItsLength_KeepsBothFilesAsync(string operation, bool async)
    {
        var directory = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports", ("summary.txt", "draft"));

        foreach (var supportsPosition in new[] { true, false })
        {
            var operations = new DeclaredLengthOperations(directory.FileSystem) { ReadableLength = 2, DeclaredLength = 7, SupportsPosition = supportsPosition };
            var source = new FileSystem(operations).GetFile("/incoming/summary.txt");

            await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, destination.GetFile("summary.txt")));

            Assert.Equal(["summary.txt=summary"], GetContent(directory));
            Assert.Equal(["summary.txt=draft"], GetContent(destination));
        }
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceEndsBeforeItsLength_StorageWithoutConcurrentWrite_KeepsBothFilesAsync(string operation, bool async)
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations, supportsConcurrentWrite: false);
        operations.SupportsDirectAccess = true;
        var directory = fileSystem.GetDirectory("/reports");
        directory.GetFile("summary.txt").WriteAllText("summary");
        directory.GetFile("copy.txt").WriteAllText("draft");
        var source = new FileSystem(new DeclaredLengthOperations(fileSystem) { ReadableLength = 2, DeclaredLength = 7 }).GetFile("/reports/summary.txt");

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, directory.GetFile("copy.txt")));

        Assert.Equal(["copy.txt=draft", "summary.txt=summary"], GetContent(directory));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceEndsBetweenLinkLengthAndItsLength_KeepsBothFilesAsync(string operation, bool async)
    {
        var directory = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports", ("summary.txt", "draft"));
        var operations = new DeclaredLengthOperations(directory.FileSystem) { ReadableLength = 5, DeclaredLength = 7, LinkLength = 3 };
        var source = new FileSystem(operations).GetFile("/incoming/summary.txt");

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, destination.GetFile("summary.txt")));

        Assert.Equal(["summary.txt=summary"], GetContent(directory));
        Assert.Equal(["summary.txt=draft"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task SourceWithInexactLength_IsTransferredAsync(string operation, bool async)
    {
        foreach (var declaredLength in new long?[] { null, -1, 0, 5, 7, 43 })
        {
            var directory = CreateDirectory("/incoming", ("summary.txt", "summary"));
            var destination = CreateDirectory("/reports", ("summary.txt", "draft"));
            var source = new FileSystem(new DeclaredLengthOperations(directory.FileSystem) { DeclaredLength = declaredLength }).GetFile("/incoming/summary.txt");

            await TransferAsync(operation, async, source, destination.GetFile("summary.txt"));

            Assert.Equal(["summary.txt=summary"], GetContent(destination));
        }
    }

    [Theory]
    [InlineData(nameof(FileSystemExtensions.Copy), false)]
    [InlineData(nameof(FileSystemExtensions.Copy), true)]
    [InlineData(nameof(FileSystemExtensions.Move), false)]
    [InlineData(nameof(FileSystemExtensions.Move), true)]
    public async Task SourceWithoutLinkLength_IsTransferredAsync(string operation, bool async)
    {
        var directory = CreateDirectory("/incoming", ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports", ("summary.txt", "draft"));
        var source = new FileSystem(new DeclaredLengthOperations(directory.FileSystem) { SupportsLinkLength = false }).GetFile("/incoming/summary.txt");

        await TransferAsync(operation, async, source, destination.GetFile("summary.txt"));

        Assert.Equal(["summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OverwriteFails_KeepsTheDestinationAsync(bool async)
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations);
        var source = fileSystem.GetFile("/summary.txt");
        source.WriteAllText("summary");
        var destination = fileSystem.GetFile("/archive.txt");
        destination.WriteAllText("archive");
        operations.Failing = FailingFileSystemOperations.FailingOperation.MoveFile;

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, source, destination));

        Assert.Equal("archive", fileSystem.GetFile("/archive.txt").ReadAllText());
        Assert.Equal("summary", fileSystem.GetFile("/summary.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_FailsAfterTheMove_LinksReportTheCurrentStateAsync(bool async)
    {
        var fileSystem = new FileSystem(new InterruptedMoveOperations(MemoryFileSystem.CreateMemory()));
        fileSystem.GetFile("/reports/summary.txt").WriteAllText("summary");
        fileSystem.GetDirectory("/archive").Create();
        var (sourceFile, destinationFile) = (fileSystem.GetFile("/reports/summary.txt"), fileSystem.GetFile("/reports/notes.txt"));
        var (source, destination) = (fileSystem.GetDirectory("/reports"), fileSystem.GetDirectory("/archive/reports"));

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, sourceFile, destinationFile));
        Assert.Equal((false, true), (sourceFile.Exists, destinationFile.Exists));

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, source, destination));
        Assert.Equal((false, true), (source.Exists, destination.Exists));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_ReadOnlySource_CopiesNothingAsync(bool async)
    {
        var source = ReadOnlyFileSystemOperations.CreateFileSystem(out var writable).GetDirectory("/reports");
        writable.GetFile("/reports/summary.txt").WriteAllText("summary");
        var destination = CreateDirectory("/archive");

        await Assert.ThrowsAsync<NotSupportedException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, source, destination));
        await Assert.ThrowsAsync<NotSupportedException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, source.GetFile("summary.txt"), destination.GetFile("summary.txt")));

        Assert.Empty(GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task DestinationOfAnotherType_IsKeptAsync(string operation, bool async)
    {
        var source = CreateDirectory("/incoming", ("notes.txt", "notes"), ("summary/january.txt", "january"));
        var destination = CreateDirectory("/reports", ("notes.txt/draft.txt", "draft"), ("summary", "summary"));

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source.GetFile("notes.txt"), destination.GetFile("notes.txt")));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source.GetDirectory("summary"), destination.GetDirectory("summary")));
        await Assert.ThrowsAsync<IOException>(() => MergeAsync(operation, async, source.GetDirectory("summary"), destination.GetDirectory("summary")));

        Assert.Equal(["notes.txt=notes", "summary/january.txt=january"], GetContent(source));
        Assert.Equal(["notes.txt/draft.txt=draft", "summary=summary"], GetContent(destination));
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task TransferTo_NameChangedByTheConflict_ReturnsTheNewLinkAsync(string operation, bool async)
    {
        const FileSystemConflictResolveMode mode = FileSystemConflictResolveMode.ChangeSourceName;

        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));
        var destination = CreateDirectory("/archive", ("summary.txt", "other"), ("2026/january.txt", "other"));

        Assert.Equal("/archive/summary 2.txt", (await TransferToAsync(source.GetFile("summary.txt"))).FullName);
        Assert.Equal("/archive/2026 2", (await TransferToAsync(source.GetDirectory("2026"))).FullName);
        Assert.Equal(["2026 2/january.txt=january", "2026/january.txt=other", "summary 2.txt=summary", "summary.txt=other"], GetContent(destination));

        async Task<FileSystemStructureLink> TransferToAsync(FileSystemStructureLink link) => (operation, async) switch
        {
            (nameof(FileSystemExtensions.Move), true) => await link.MoveToAsync(destination, mode),
            (nameof(FileSystemExtensions.Move), false) => link.MoveTo(destination, mode),
            (_, true) => await link.CopyToAsync(destination, mode),
            _ => link.CopyTo(destination, mode)
        };
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task TransferTo_SkippedOrNestedConflict_ReturnsTheRequestedLinkAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));
        var destination = CreateDirectory("/archive", ("summary.txt", "other"), ("reports/2026/january.txt", "other"));

        Assert.Equal("/archive/summary.txt", (await TransferToAsync(source.GetFile("summary.txt"))).FullName);
        Assert.Equal("/archive/reports", (await TransferToAsync(source)).FullName);
        Assert.Equal(["reports/2026 2/january.txt=january", "reports/2026/january.txt=other", "reports/summary.txt=summary", "summary.txt=other"], GetContent(destination));

        async Task<FileSystemStructureLink> TransferToAsync(FileSystemStructureLink link) => (operation, async) switch
        {
            (nameof(FileSystemExtensions.Move), true) => await link.MoveToAsync(destination, Resolve),
            (nameof(FileSystemExtensions.Move), false) => link.MoveTo(destination, Resolve),
            (_, true) => await link.CopyToAsync(destination, Resolve),
            _ => link.CopyTo(destination, Resolve)
        };

        static FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to) => from.Name switch
        {
            "reports" => FileSystemConflictResolveMode.MergeDirectories,
            "2026" => FileSystemConflictResolveMode.ChangeSourceName,
            _ => FileSystemConflictResolveMode.Skip
        };
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task TransferTo_SourceEndsWithParentSegmentOfServer_KeepsTheDestinationAsync(string operation, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" });
        fileSystem.GetFile("/home/reports/2026/january.txt").WriteAllText("january");
        var source = fileSystem.GetDirectory("reports/2026/..");
        var storage = CreateDirectory("/backup", ("archive/2025.txt", "2025"), ("notes.txt", "notes"));
        var destination = storage.GetDirectory("archive");

        await Assert.ThrowsAsync<IOException>(() => (operation, async) switch
        {
            (nameof(FileSystemExtensions.Move), true) => source.MoveToAsync(destination, true),
            (nameof(FileSystemExtensions.Move), false) => Task.Run(() => source.MoveTo(destination, true)),
            (_, true) => source.CopyToAsync(destination, true),
            _ => Task.Run(() => source.CopyTo(destination, true))
        });

        Assert.Equal(["archive/2025.txt=2025", "notes.txt=notes"], GetContent(storage));
        Assert.True(fileSystem.GetFile("/home/reports/2026/january.txt").Exists);
    }

    [Theory]
    [InlineData("/", false)]
    [InlineData("/", true)]
    [InlineData("/reports/..", false)]
    [InlineData("/reports/..", true)]
    public async Task CopyTo_Root_CopiesItsContentToTheDestinationAsync(string name, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary")).FileSystem.GetDirectory(name);
        var destination = MemoryFileSystem.CreateMemory().GetDirectory("/archive");

        var result = async ? await source.CopyToAsync(destination) : source.CopyTo(destination);

        Assert.Equal(destination, result);
        Assert.Equal(["reports/summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData("/", false)]
    [InlineData("/", true)]
    [InlineData("/reports/..", false)]
    [InlineData("/reports/..", true)]
    public async Task CopyTo_RootWithOverwrite_ReplacesOnlyTheSameNamesAsync(string name, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary")).FileSystem.GetDirectory(name);
        var destination = CreateDirectory("/archive", ("notes.txt", "notes"), ("reports/2025.txt", "2025"));

        var result = async ? await source.CopyToAsync(destination, true) : source.CopyTo(destination, true);

        Assert.Equal(destination, result);
        Assert.Equal(["notes.txt=notes", "reports/summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MoveTo_RootWithOverwrite_ReplacesOnlyTheSameNamesAsync(bool async)
    {
        foreach (var fileSystem in new[] { MemoryFileSystem.CreateMemory(), new FileSystem(new PrefixFileSystemOperations()) })
        {
            var source = fileSystem.GetDirectory("/");
            source.GetFile("reports/summary.txt").WriteAllText("summary");
            var destination = CreateDirectory("/archive", ("notes.txt", "notes"), ("reports/2025.txt", "2025"));

            var result = async ? await source.MoveToAsync(destination, true) : source.MoveTo(destination, true);

            Assert.Equal(destination, result);
            Assert.Equal(["notes.txt=notes", "reports/summary.txt=summary"], GetContent(destination));
            Assert.Empty(source.GetLinks());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_EmptyMountedPrefixWithinOneFileSystem_KeepsTheDestinationAsync(bool async)
    {
        var storage = new FileSystem(new PrefixFileSystemOperations());
        var destination = CreateDirectory("/reports", ("notes.txt", "notes"));
        var root = Mount(("incoming", storage.GetDirectory("/")), ("archive", destination.Parent!));

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => TransferAsync(nameof(FileSystemExtensions.Move), async, root.GetDirectory("incoming/2026"), root.GetDirectory("archive/reports")));

        Assert.Equal(["notes.txt=notes"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_PrefixFilledAfterItsLinkWasRead_TransfersItsContentAsync(bool async)
    {
        var storage = new FileSystem(new PrefixFileSystemOperations());
        storage.GetFile("/reports/notes.txt").WriteAllText("notes");
        var source = storage.GetDirectory("/incoming");
        Assert.False(source.Exists);
        storage.GetFile("/incoming/summary.txt").WriteAllText("summary");

        await TransferAsync(nameof(FileSystemExtensions.Move), async, source, storage.GetDirectory("/reports"));

        Assert.Equal(["summary.txt=summary"], GetContent(storage.GetDirectory("/reports")));
        Assert.False(storage.GetDirectory("/incoming").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_NameChangedByTheConflict_SkipsNamesInAnotherLetterCaseAsync(bool async)
    {
        var directory = new FileSystem(new PrefixFileSystemOperations(StringComparison.OrdinalIgnoreCase)).GetDirectory("/reports");
        directory.GetFile("report.txt").WriteAllText("first");
        directory.GetFile("Report 2.txt").WriteAllText("second");

        await CopyWithNewNameAsync(async, directory.GetFile("report.txt"), directory.GetFile("report.txt"));

        Assert.Equal("second", directory.GetFile("Report 2.txt").ReadAllText());
        Assert.Equal("first", directory.GetFile("report 3.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_NameWithoutParentChangedByTheConflict_KeepsTheExistingFileAsync(bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations());
        fileSystem.GetFile("report.txt").WriteAllText("first");
        fileSystem.GetFile("report 2.txt").WriteAllText("second");

        await CopyWithNewNameAsync(async, fileSystem.GetFile("report.txt"), fileSystem.GetFile("report.txt"));

        Assert.Equal("second", fileSystem.GetFile("report 2.txt").ReadAllText());
        Assert.Equal("first", fileSystem.GetFile("report 3.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_DirectoryNameWithoutParentChangedByTheConflict_KeepsTheExistingDirectoryAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("january.txt", "new"));
        var fileSystem = new FileSystem(new PrefixFileSystemOperations());
        fileSystem.GetFile("reports/january.txt").WriteAllText("first");
        fileSystem.GetFile("reports 2/january.txt").WriteAllText("second");

        if (async)
            await source.CopyAsync(fileSystem.GetDirectory("reports"), FileSystemConflictResolveMode.ChangeSourceName);
        else
            source.Copy(fileSystem.GetDirectory("reports"), FileSystemConflictResolveMode.ChangeSourceName);

        Assert.Equal("first", fileSystem.GetFile("reports/january.txt").ReadAllText());
        Assert.Equal("second", fileSystem.GetFile("reports 2/january.txt").ReadAllText());
        Assert.Equal("new", fileSystem.GetFile("reports 3/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SyncWith_IgnoredDestinationPaths_AreKeptAsync(bool async, bool removeNotExisting)
    {
        var source = CreateDirectory("/incoming", ("config.json", "new"), ("logs", "file"), ("data/january.txt", "january"), ("summary.txt", "summary"));
        var destination = CreateDirectory("/reports", ("config.json", "old"), ("logs/today.txt", "today"), ("data", "file"));
        var mode = removeNotExisting ? FileSystemSynchronizeMode.OneWayWithRemoveNotExisting : FileSystemSynchronizeMode.OneWay;

        await SyncAsync(async, source, destination, mode, ["/reports/config.json", "/reports/logs", "/reports/data"]);

        Assert.Equal(["config.json=old", "data=file", "logs/today.txt=today", "summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_FileReplacesDirectoryWithIgnoredPath_ThrowsIOExceptionAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("logs", "file"));
        var destination = CreateDirectory("/reports", ("logs/today.txt", "today"), ("logs/old.txt", "old"));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, ["/reports/logs/today.txt"]));

        Assert.Equal(["logs/old.txt=old", "logs/today.txt=today"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_FileReplacesDirectoryWithNestedIgnoredPath_ThrowsIOExceptionAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("logs", "file"));
        var destination = CreateDirectory("/reports", ("logs/2026/today.txt", "today"));

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, ["/reports/logs/2026/today.txt"]));

        Assert.Equal(["logs/2026/today.txt=today"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_IgnoredPathMissingInReplacedDirectory_ReplacesItAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("logs", "file"));
        var destination = CreateDirectory("/reports", ("logs/old.txt", "old"));

        await SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, ["/reports/logs/today.txt"]);

        Assert.Equal(["logs=file"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_IgnoredPathWithoutLeadingSeparator_IsKeptAsync(bool async)
    {
        var destination = new FileSystem(new PrefixFileSystemOperations()).GetDirectory("/reports");
        destination.GetFile("config.json").WriteAllText("old");

        await SyncAsync(async, CreateDirectory("/incoming", ("config.json", "new")), destination, FileSystemSynchronizeMode.OneWay, ["reports/config.json"]);

        Assert.Equal(["config.json=old"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_IgnoredMountOfTheDestination_CopiesTheOtherMountsAsync(bool async)
    {
        var storage = CreateDirectory("/backups", ("current/notes.txt", "notes"), ("reports/summary.txt", "summary"));
        var source = Mount(("current", storage.GetDirectory("current")), ("reports", storage.GetDirectory("reports")));

        await SyncAsync(async, source, storage.GetDirectory("current"), FileSystemSynchronizeMode.OneWay, ["/current"]);

        Assert.Equal(["current/notes.txt=notes", "current/reports/summary.txt=summary", "reports/summary.txt=summary"], GetContent(storage));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_DestinationWithSeveralMountedStorages_SynchronizesEachOneAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("2025/summary.txt", "first"), ("2026/summary.txt", "second"));
        var previous = CreateDirectory("/previous", ("stale.txt", "stale"));
        var current = CreateDirectory("/current", ("summary.txt", "old"));

        await SyncAsync(async, source, Mount(("2025", previous), ("2026", current)), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []);

        Assert.Equal(["summary.txt=first"], GetContent(previous));
        Assert.Equal(["summary.txt=second"], GetContent(current));
    }

    [Theory]
    [InlineData("reports", "/home/reports", false)]
    [InlineData("reports", "/home/reports", true)]
    [InlineData("/home/reports", "reports", false)]
    [InlineData("/home/reports", "./reports", true)]
    public async Task SyncWith_IgnoredPathRelativeToTheWorkingDirectory_IsKeptAsync(string name, string ignoredName, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" });
        fileSystem.GetFile("/home/reports/keep/notes.txt").WriteAllText("notes");
        fileSystem.GetFile("/home/reports/stale.txt").WriteAllText("stale");

        await SyncAsync(async, CreateDirectory("/incoming", ("summary.txt", "summary")), fileSystem.GetDirectory(name), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [ignoredName + "/keep"]);

        Assert.Equal(["keep/notes.txt=notes", "summary.txt=summary"], GetContent(fileSystem.GetDirectory("/home/reports")));
    }

    [Theory]
    [InlineData(true, false, "reports")]
    [InlineData(true, false, "/reports")]
    [InlineData(false, true, "reports")]
    [InlineData(false, true, "/reports")]
    [InlineData(true, true, "reports")]
    [InlineData(true, true, "/reports")]
    [InlineData(false, false, "reports")]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_IgnoredPaths_MatchSourceAndDestination(bool rootedSource, bool rootedDestination, string directoryPath)
    {
        var (source, destination) = CreateReportDirectories(rootedSource, rootedDestination);

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [directoryPath + "/draft.txt", directoryPath + "/notes.txt"]);

        Assert.Equal(["notes.txt", "summary.txt"], destination.GetFiles().Select(x => x.Name).Order());
    }

    [Theory]
    [InlineData(true, false, "reports")]
    [InlineData(true, false, "/reports")]
    [InlineData(false, true, "reports")]
    [InlineData(false, true, "/reports")]
    [InlineData(true, true, "reports")]
    [InlineData(true, true, "/reports")]
    [InlineData(false, false, "reports")]
    [Trait("Category", nameof(FileSystemExtensions.SyncWithAsync))]
    public async Task SyncWithAsync_IgnoredPaths_MatchSourceAndDestinationAsync(bool rootedSource, bool rootedDestination, string directoryPath)
    {
        var (source, destination) = CreateReportDirectories(rootedSource, rootedDestination);

        await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [directoryPath + "/draft.txt", directoryPath + "/notes.txt"]);

        Assert.Equal(["notes.txt", "summary.txt"], destination.GetFiles().Select(x => x.Name).Order());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public async Task SyncWith_IgnoredPathInsideRemovedDirectory_KeepsOnlyThatPathAsync(bool async)
    {
        var (source, destination) = CreateReportDirectories(true, true);
        destination.GetFile("archive/2025/notes.txt").WriteAllText("notes");
        destination.GetFile("archive/2025/stale.txt").WriteAllText("stale");
        destination.GetFile("archive/2024/stale.txt").WriteAllText("stale");
        destination.GetFile("empty/stale.txt").WriteAllText("stale");
        string[] ignoredPaths = ["/reports/archive/2025/notes.txt", "/reports/empty/missing.txt"];

        if (async)
            await source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ignoredPaths);
        else
            source.SyncWith(destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, ignoredPaths);

        Assert.Equal(
            ["archive", "archive/2025", "archive/2025/notes.txt", "draft.txt", "summary.txt"],
            destination.GetLinks("*", true).Select(x => x.GetRelativeNameTo(destination)).Order());
    }

    [Fact]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public void SyncWith_EmptyIgnoredPath_DoesNotMatchTheRoot()
    {
        var source = CreateFileSystem(false).GetDirectory("/");
        source.GetFile("summary.txt").WriteAllText("summary");
        var destination = CreateFileSystem(true).GetDirectory("reports");

        source.SyncWith(destination, FileSystemSynchronizeMode.OneWay, [string.Empty]);

        Assert.True(destination.GetFile("summary.txt").Exists);
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task TopLevelNamesInAnotherLetterCase_AreComparedInTheListingAsync(string operation, bool async)
    {
        foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            var fileSystem = new FileSystem(new PrefixFileSystemOperations(comparison) { WorkingDirectory = "/home" });
            fileSystem.GetFile("notes.txt").WriteAllText("source");
            if (comparison == StringComparison.Ordinal)
                fileSystem.GetFile("Notes.txt").WriteAllText("destination");

            await TransferAsync(operation, async, fileSystem.GetFile("notes.txt"), fileSystem.GetFile("Notes.txt"));

            Assert.Equal("source", fileSystem.GetFile("Notes.txt").ReadAllText());
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task RelativeAndAbsoluteName_KeepTheContentAsync(string operation, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations { WorkingDirectory = "/home" });
        fileSystem.GetFile("/home/reports/summary.txt").WriteAllText("summary");

        foreach (var name in new[] { "reports", "./reports", "/home/./reports", "reports/../reports" })
        {
            await TransferAsync(operation, async, fileSystem.GetFile(name + "/summary.txt"), fileSystem.GetFile("/home/reports/summary.txt"));
            await TransferAsync(operation, async, fileSystem.GetDirectory("/home/reports"), fileSystem.GetDirectory(name));

            Assert.Equal("summary", fileSystem.GetFile("/home/reports/summary.txt").ReadAllText());
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task RelativeAndRootedName_StorageWithoutWorkingDirectory_AreDifferentFilesAsync(string operation, bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations());
        fileSystem.GetFile("notes.txt").WriteAllText("relative");
        fileSystem.GetFile("/notes.txt").WriteAllText("rooted");

        await TransferAsync(operation, async, fileSystem.GetFile("notes.txt"), fileSystem.GetFile("/notes.txt"));

        Assert.Equal("relative", fileSystem.GetFile("/notes.txt").ReadAllText());
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), fileSystem.GetFile("notes.txt").Exists);
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    public async Task Transfer_OneStorageMountedTwice_KeepsTheContentAsync(string operation, bool async, bool nested)
    {
        var directory = MemoryFileSystem.CreateMemory().GetDirectory("/archive");
        directory.GetFile("Reports/Notes.txt").WriteAllText("content");
        var root = Mount(("first", directory), ("second", nested ? Mount(directory) : directory));

        await TransferAsync(operation, async, root.GetFile("first/Reports/Notes.txt"), root.GetFile("second/Reports/Notes.txt"));
        await TransferAsync(operation, async, root.GetDirectory("second/Reports"), root.GetDirectory("first/Reports"));

        Assert.Equal("content", directory.GetFile("Reports/Notes.txt").ReadAllText());
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_OneStorageInTwoFileSystems_KeepsTheContentAsync(string operation, bool async)
    {
        foreach (var isFlat in new[] { false, true })
        {
            var (source, destination, storage) = OpenTwice(isFlat, "/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));
            var mounted = Mount(("current", source), ("backup", destination));

            foreach (var (from, to) in new[] { (source, destination), (mounted.GetDirectory("current"), mounted.GetDirectory("backup")) })
            {
                await TransferAsync(operation, async, from.GetFile("summary.txt"), to.GetFile("summary.txt"));
                await TransferAsync(operation, async, from.GetDirectory("2026"), to.GetDirectory("2026"));
                await TransferAsync(operation, async, from, to);
                await MergeAsync(operation, async, from, to);

                Assert.Equal(["2026/january.txt=january", "summary.txt=summary"], GetContent(storage));
            }
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_OneStorageInTwoFileSystems_OtherNames_AreTransferredAsync(string operation, bool async)
    {
        var (source, destination, storage) = OpenTwice(false, "/reports", ("summary.txt", "summary"), ("notes.txt", "outdated"), ("2026/january.txt", "january"));

        await TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("notes.txt"));
        await TransferAsync(operation, async, source.GetDirectory("2026"), destination.GetDirectory("2025"));

        Assert.Equal("summary", storage.GetFile("notes.txt").ReadAllText());
        Assert.Equal("january", storage.GetFile("2025/january.txt").ReadAllText());
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), storage.GetFile("summary.txt").Exists);
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), storage.GetDirectory("2026").Exists);
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_OneStorageInTwoFileSystems_FailedRequest_KeepsTheContentAsync(string operation, bool async)
    {
        await CheckEachCallAsync((source, destination) => TransferAsync(operation, async, source, destination));
        await CheckEachCallAsync((source, destination) => TransferAsync(operation, async, source.GetDirectory("2026"), destination.GetDirectory("2026")));

        // A copy of a file onto itself is not atomic
        if (operation == nameof(FileSystemExtensions.Move))
        {
            await CheckEachCallAsync((source, destination) => TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("summary.txt")));
            await CheckEachCallAsync((source, destination) => MergeAsync(operation, async, source, destination));
        }

        static async Task CheckEachCallAsync(Func<DirectoryLink, DirectoryLink, Task> transfer)
        {
            var hasFailed = true;
            for (var failedCall = 1; hasFailed; failedCall++)
            {
                hasFailed = false;
                var callCount = 0;
                var storage = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));

                try { await transfer(Open(storage.FileSystem, Fail).GetDirectory("/reports"), Open(storage.FileSystem, Fail).GetDirectory("/reports")); }
                catch (IOException) { /* ignored */ }

                Assert.Equal(["2026/january.txt=january", "summary.txt=summary"], GetContent(storage).Where(x => x.EndsWith("january") || x.EndsWith("summary")));

                void Fail(string request, string fullName)
                {
                    if (++callCount != failedCall)
                        return;

                    hasFailed = true;
                    throw new IOException($"{request} failed.");
                }
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OneStorageInTwoFileSystems_OverwriteInsideMergedDirectory_KeepsTheContentAsync(bool async)
    {
        var (source, destination, storage) = OpenTwice(false, "/reports", ("2026/january.txt", "january"));

        if (async)
            await source.MoveAsync(destination, Resolve);
        else
            source.Move(destination, Resolve);

        Assert.Equal(["2026/january.txt=january"], GetContent(storage));

        static FileSystemConflictResolveMode Resolve(IFileSystemLink from, IFileSystemLink to)
        {
            return from.Name == "reports"
                ? FileSystemConflictResolveMode.MergeDirectories
                : FileSystemConflictResolveMode.Overwrite;
        }
    }

    [Theory]
    [InlineData("WriteFile", true, false)]
    [InlineData("WriteFile", true, true)]
    [InlineData("DeleteFile", false, false)]
    [InlineData("DeleteFile", false, true)]
    public async Task Move_OneStorageInTwoFileSystems_FailedRequest_IsReportedToTheResolverAsync(string failedRequest, bool isReported, bool async)
    {
        var storage = CreateDirectory("/reports", ("summary.txt", "summary"));
        var source = Open(storage.FileSystem).GetFile("/reports/summary.txt");
        var destination = Open(storage.FileSystem, (request, _) => { if (request == failedRequest) throw new IOException("The connection was lost."); }).GetFile("/reports/summary.txt");
        var messages = new List<string>();

        if (async)
            await source.MoveAsync(destination, FileSystemConflictResolveMode.Overwrite, Resolve);
        else
            source.Move(destination, FileSystemConflictResolveMode.Overwrite, Resolve);

        Assert.Equal(isReported ? ["The connection was lost."] : [], messages);
        Assert.Equal("summary", storage.GetFile("summary.txt").ReadAllText());

        FileSystemExceptionResolveMode Resolve(IFileSystemLink from, IFileSystemLink to, Exception exception, int attempt)
        {
            messages.Add(exception.Message);
            return FileSystemExceptionResolveMode.Skip;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_OneStorageInTwoFileSystems_OtherLetterCase_KeepsTheContentAsync(bool async)
    {
        foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            var storage = new FileSystem(new PrefixFileSystemOperations(comparison));
            storage.GetFile("/reports/Summary.txt").WriteAllText("draft");
            storage.GetFile("/reports/summary.txt").WriteAllText("final");

            await TransferAsync(nameof(FileSystemExtensions.Move), async, Open(storage).GetFile("/reports/summary.txt"), Open(storage).GetFile("/reports/Summary.txt"));

            Assert.Equal("final", Assert.Single(storage.GetDirectory("/reports").GetFiles()).ReadAllText());
        }
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_AnotherStorageWithEqualFiles_ReplacesThemAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "final"), ("2026/january.txt", "january"));
        var destination = CreateDirectory("/reports", ("summary.txt", "draft"), ("2026/january.txt", "JANUARY"), ("2026/stale.txt", "stale"), ("notes.txt", "notes"));
        SetModifyTime([.. source.GetFiles("*", true), .. destination.GetFiles("*", true)]);

        await TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("summary.txt"));
        await TransferAsync(operation, async, source.GetDirectory("2026"), destination.GetDirectory("2026"));

        Assert.Equal(["2026/january.txt=january", "notes.txt=notes", "summary.txt=final"], GetContent(destination));
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy) ? ["2026/january.txt=january", "summary.txt=final"] : [], GetContent(source));
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_AnotherStorageWithOtherFiles_WritesOnlyTheirNamesAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "final"), ("2026/january.txt", "january"));
        var storage = CreateDirectory("/reports", ("summary.txt", "outdated"), ("2026/january.txt", "JANUARY"));
        SetModifyTime([.. source.GetFiles("*", true), storage.GetFile("summary.txt")]);
        var writtenNames = new HashSet<string>();
        var destination = Open(storage.FileSystem, (request, fullName) => { if (request == "WriteFile") writtenNames.Add(fullName); }).GetDirectory("/reports");

        await TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("summary.txt"));
        await TransferAsync(operation, async, source.GetDirectory("2026"), destination.GetDirectory("2026"));

        Assert.Equal(["/reports/2026/january.txt", "/reports/summary.txt"], writtenNames.Order());
        Assert.Equal(["2026/january.txt=january", "summary.txt=final"], GetContent(storage));
    }

    [Theory]
    [MemberData(nameof(CopyAndMove))]
    public async Task Transfer_NoWriteAccess_WritesNothingAsync(string operation, bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "final"));
        var storage = PermissionFileSystemOperations.CreateFileSystem(out var operations).GetDirectory("/reports");
        storage.GetFile("summary.txt").WriteAllText("draft");
        SetModifyTime([source.GetFile("summary.txt"), storage.GetFile("summary.txt")]);
        operations.WriteDenied.UnionWith(["/", "/reports"]);
        var destination = Open(storage.FileSystem, (request, _) => Assert.NotEqual("WriteFile", request)).GetDirectory("/reports");

        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("summary.txt")));
        await Assert.ThrowsAsync<IOException>(() => TransferAsync(operation, async, source, destination));

        Assert.Equal(["summary.txt=draft"], GetContent(storage));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_SourceThatReportsEveryName_ReplacesTheDirectoryAsync(bool async)
    {
        var storage = CreateDirectory("/reports", ("summary.txt", "final"));
        var destination = CreateDirectory("/reports", ("summary.txt", "draft"));
        SetModifyTime([storage.GetFile("summary.txt"), destination.GetFile("summary.txt")]);

        await TransferAsync(nameof(FileSystemExtensions.Copy), async, new FileSystem(new UnknownKindOperations(storage.FileSystem)).GetDirectory("/reports"), destination);

        Assert.Equal(["summary.txt=final"], GetContent(destination));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Move_OntoExistingMountedDirectoryWithOverwrite_ReplacesItAsync(bool async, bool nested)
    {
        var storage = CreateDirectory("/reports", ("draft/2026/january.txt", "january"), ("summary/stale.txt", "stale"));
        var mounted = nested ? Mount(Mount(storage)) : Mount(storage);
        var destination = mounted.GetDirectory("summary");

        await TransferAsync(nameof(FileSystemExtensions.Move), async, mounted.GetDirectory("draft"), destination);

        Assert.Equal(["summary/2026/january.txt=january"], GetContent(storage));
        Assert.False(storage.GetDirectory("draft").Exists);
        Assert.True(destination.Exists);
        Assert.Equal("january", destination.GetFile("2026/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_BetweenStoragesOfOneVirtualDirectory_ReplacesTheDestinationAsync(bool async)
    {
        const string operation = nameof(FileSystemExtensions.Move);

        var incoming = CreateDirectory("/incoming", ("summary.txt", "new"), ("2026/january/notes.txt", "notes"));
        var reports = CreateDirectory("/reports", ("summary.txt", "old"), ("2026/stale.txt", "stale"));
        var root = Mount(("incoming", incoming), ("reports", reports));

        await TransferAsync(operation, async, root.GetFile("incoming/summary.txt"), root.GetFile("reports/summary.txt"));
        await TransferAsync(operation, async, root.GetDirectory("incoming/2026"), root.GetDirectory("reports/2026"));

        Assert.Empty(incoming.GetLinks());
        Assert.Equal(["2026/january/notes.txt=notes", "summary.txt=new"], GetContent(reports));
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    public async Task Transfer_CaseInsensitiveFileSystem_KeepsTheContentAsync(string operation, bool async, bool changesParent)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations(StringComparison.OrdinalIgnoreCase));
        fileSystem.GetFile("/Reports/2026/Notes.txt").WriteAllText("content");

        if (changesParent)
        {
            await TransferAsync(operation, async, fileSystem.GetFile("/Reports/2026/Notes.txt"), fileSystem.GetFile("/reports/2026/Notes.txt"));
            await TransferAsync(operation, async, fileSystem.GetDirectory("/Reports/2026"), fileSystem.GetDirectory("/reports/2026"));
        }
        else
        {
            await TransferAsync(operation, async, fileSystem.GetFile("/Reports/2026/Notes.txt"), fileSystem.GetFile("/Reports/2026/notes.txt"));
            await TransferAsync(operation, async, fileSystem.GetDirectory("/Reports"), fileSystem.GetDirectory("/reports"));
        }

        Assert.Equal("content", fileSystem.GetFile("/reports/2026/notes.txt").ReadAllText());
        Assert.Single(fileSystem.GetDirectory("/").GetFiles("*", true));
        if (operation == nameof(FileSystemExtensions.Move))
            Assert.Equal("reports", Assert.Single(fileSystem.GetDirectory("/").GetLinks()).Name);
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    public async Task Transfer_CaseSensitiveFileSystem_ReplacesTheOtherLinkAsync(string operation, bool async, bool isDirectory)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("/Reports/Notes.txt").WriteAllText("source");
        fileSystem.GetFile("/reports/Notes.txt").WriteAllText("destination");
        fileSystem.GetFile("/reports/stale.txt").WriteAllText("destination");

        if (isDirectory)
            await TransferAsync(operation, async, fileSystem.GetDirectory("/Reports"), fileSystem.GetDirectory("/reports"));
        else
            await TransferAsync(operation, async, fileSystem.GetFile("/Reports/Notes.txt"), fileSystem.GetFile("/reports/Notes.txt"));

        Assert.Equal("source", fileSystem.GetFile("/reports/Notes.txt").ReadAllText());
        Assert.Equal(!isDirectory, fileSystem.GetFile("/reports/stale.txt").Exists);
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), fileSystem.GetFile("/Reports/Notes.txt").Exists);
    }

    [Theory]
    [MemberData(nameof(CopyAndMoveWithFlag))]
    public async Task Transfer_CaseSensitiveFileSystem_CreatesTheOtherLinkAsync(string operation, bool async, bool isDirectory)
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        fileSystem.GetFile("/Reports/Notes.txt").WriteAllText("source");

        if (isDirectory)
            await TransferAsync(operation, async, fileSystem.GetDirectory("/Reports"), fileSystem.GetDirectory("/reports"));
        else
            await TransferAsync(operation, async, fileSystem.GetFile("/Reports/Notes.txt"), fileSystem.GetFile("/Reports/notes.txt"));

        Assert.Equal("source", fileSystem.GetFile(isDirectory ? "/reports/Notes.txt" : "/Reports/notes.txt").ReadAllText());
        Assert.Equal(operation == nameof(FileSystemExtensions.Copy), fileSystem.GetFile("/Reports/Notes.txt").Exists);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_EmptyFile_CreatesItAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("empty.txt", ""));
        var destination = CreateDirectory("/reports");

        await SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, [], comparer: (x, y) => x.Length == y.Length);

        Assert.Equal(["empty.txt="], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_EntriesOfAnotherType_AreReplacedAsync(bool async)
    {
        var source = CreateDirectory("/incoming", ("archive/2025.txt", "2025"), ("logs", "logs"), ("notes.txt", "notes"));
        var destination = CreateDirectory("/reports", ("archive", "file"), ("logs/today.txt", "today"));

        await SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, []);

        Assert.Equal(["archive/2025.txt=2025", "logs=logs", "notes.txt=notes"], GetContent(destination));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task SyncWith_ChangedFile_KeepsTheLastWriteTimeAsync(bool async, bool mounted)
    {
        var modifyTime = new DateTime(2026, 3, 14, 9, 30, 0);
        var source = CreateDirectory("/incoming", ("notes.txt", "notes"), ("summary.txt", "summary"));
        foreach (var file in source.GetFiles())
            file.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = modifyTime });
        var destination = CreateDirectory("/reports", ("notes.txt", "old notes"));

        await SyncAsync(async, source, mounted ? Mount(destination) : destination, FileSystemSynchronizeMode.OneWay, []);

        Assert.Equal([modifyTime, modifyTime], destination.FileSystem.GetDirectory("/reports").GetFiles().Select(x => x.ModifyTime));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_FileAndDirectoryWithOneName_ThrowsIOExceptionAsync(bool async)
    {
        var fileSystem = new FileSystem(new PrefixFileSystemOperations());
        fileSystem.GetFile("/reports/v1.2").WriteAllText("file");
        fileSystem.GetFile("/reports/v1.2/summary.txt").WriteAllText("summary");

        foreach (var destination in new[] { CreateDirectory("/reports"), CreateDirectory("/reports", ("v1.2", "old")), CreateDirectory("/reports", ("v1.2/old.txt", "old")) })
            await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, fileSystem.GetDirectory("/reports"), destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task MountedStorageWithoutConcurrentWrite_CopiesAsync(string operation, bool async)
    {
        var fileSystem = FailingFileSystemOperations.CreateFileSystem(out var operations, supportsConcurrentWrite: false);
        operations.SupportsDirectAccess = true;
        var directory = fileSystem.GetDirectory("/reports");
        directory.GetFile("summary.txt").WriteAllText("summary");
        DirectoryLink[] views = [directory, Mount(directory), new FileSystem(new PassThroughOperations(fileSystem)).GetDirectory("/reports"), Mount(Mount(directory))];

        foreach (var source in views)
        {
            foreach (var destination in views)
            {
                directory.GetFile("summary.txt").WriteAllText("summary");

                await Task.Run(() => TransferAsync(operation, async, source.GetFile("summary.txt"), destination.GetFile("copy.txt"))).WaitAsync(s_hangTimeout);

                Assert.Equal("summary", directory.GetFile("copy.txt").ReadAllText());
                directory.GetFile("copy.txt").Delete();
            }
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [Trait("Category", nameof(FileSystemExtensions.SyncWith))]
    public async Task SyncWith_DestinationWithoutLastWriteTime_CopiesOnlyChangedFilesAsync(bool async, bool mounted)
    {
        var (source, _) = CreateReportDirectories(true, true);
        var operations = new PrefixFileSystemOperations { Features = FileSystemOperationsFeatures.RootedPaths, ReportsHash = true };
        var backing = new FileSystem(operations).GetDirectory("/reports");
        var destination = mounted
            ? Mount(backing.Parent!).GetDirectory("reports")
            : backing;

        await SyncAsync();
        Assert.Equal(2, operations.Items.Count(x => x == nameof(operations.WriteFile)));

        await SyncAsync();
        Assert.Equal(2, operations.Items.Count(x => x == nameof(operations.WriteFile)));

        source.GetFile("summary.txt").WriteAllText("SUMMARY");
        await SyncAsync();
        Assert.Equal(3, operations.Items.Count(x => x == nameof(operations.WriteFile)));
        Assert.Equal("SUMMARY", backing.GetFile("summary.txt").ReadAllText());

        Task SyncAsync()
        {
            if (async)
                return source.SyncWithAsync(destination, FileSystemSynchronizeMode.OneWay);

            source.SyncWith(destination, FileSystemSynchronizeMode.OneWay);
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_ProxyOfMountWithoutLastWriteTime_CopiesEveryFileAsync(bool async)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("notes.txt", "notes"));
        var storage = PrefixFileSystemOperations.CreateFileSystem(FileSystemOperationsFeatures.ConcurrentWriteOperations, out _).GetDirectory("/reports");
        storage.GetFile("notes.txt").WriteAllText("draft");
        var destination = new FileSystem(new PassThroughOperations(Mount(storage).FileSystem)).GetDirectory("/mounted");

        await SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWay, []);

        Assert.Equal(["notes.txt=notes", "summary.txt=summary"], GetContent(storage));
    }

    [Theory]
    [InlineData(nameof(FileSystemExtensions.Copy))]
    [InlineData(nameof(FileSystemExtensions.Move))]
    [InlineData(nameof(FileSystemExtensions.SyncWith))]
    public async Task AsyncTransferOfDirectory_NestedFiles_UsesNoSynchronousWriteAsync(string operation)
    {
        var source = CreateDirectory("/reports", ("summary.txt", "summary"), ("2026/january.txt", "january"));
        var operations = new RecordingProxyOperations(MemoryFileSystem.CreateMemory());
        var destination = new FileSystem(operations).GetDirectory("/archive");

        await TransferAsync(operation, true, source, destination);

        Assert.Empty(operations.Items);
        Assert.Equal(["2026/january.txt=january", "summary.txt=summary"], GetContent(destination));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_FileVersion_RestoresItsContentAsync(bool async)
    {
        var file = VersioningFileSystemOperations.CreateFileSystem(out _).GetFile("/reports/summary.txt");
        file.WriteAllText("first");
        file.WriteAllText("second");
        var version = file.GetHistoryVersions().Single();
        var archive = CreateDirectory("/archive");

        var copy = async ? await version.CopyToAsync(archive) : version.CopyTo(archive);
        if (async)
            await version.CopyAsync(file, true);
        else
            version.Copy(file, true);

        Assert.Equal("/archive/summary.txt", copy.FullName);
        Assert.Equal(["summary.txt=first"], GetContent(archive));
        Assert.Equal("first", file.FileSystem.GetFile(file.FullName).ReadAllText());
    }

    private static Task CopyWithNewNameAsync(bool async, FileLink source, FileLink destination)
    {
        return async
            ? source.CopyAsync(destination, FileSystemConflictResolveMode.ChangeSourceName)
            : Task.Run(() => source.Copy(destination, FileSystemConflictResolveMode.ChangeSourceName));
    }

    private static (DirectoryLink Source, DirectoryLink Destination) CreateReportDirectories(bool rootedSource, bool rootedDestination)
    {
        var source = CreateFileSystem(rootedSource).GetDirectory("reports");
        source.GetFile("summary.txt").WriteAllText("summary");
        source.GetFile("draft.txt").WriteAllText("draft");

        var destination = CreateFileSystem(rootedDestination).GetDirectory("reports");
        destination.GetFile("notes.txt").WriteAllText("notes");
        destination.GetFile("stale.txt").WriteAllText("stale");

        return (source, destination);
    }
    private static void SetModifyTime(FileLink[] files)
    {
        foreach (var file in files)
            file.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = new DateTime(2026, 3, 14, 9, 30, 0) });
    }
    private static FileSystem CreateFileSystem(bool rooted) => rooted ? MemoryFileSystem.CreateMemory() : new FileSystem(new PrefixFileSystemOperations());
    private static DirectoryLink MountBelow(string name, DirectoryLink virtualDirectory) => new VirtualDirectory { Entries = { new VirtualDirectoryEntry(virtualDirectory, name) } }.ToDirectory();

    private sealed class FailingReadOperations(FileSystem inner, string fullName) : ProxyFileSystemOperations(inner)
    {
        public override FileAccess GetSupportedDirectAccess(FileLink file) => 0;
        public override void ReadFile(FileLink file, Stream stream)
        {
            if (file.FullName == fullName)
                throw new IOException($"'{file.FullName}' is locked.");

            base.ReadFile(file, stream);
        }
        public override Task ReadFileAsync(FileLink file, Stream stream) => file.FullName == fullName ? throw new IOException($"'{file.FullName}' is locked.") : base.ReadFileAsync(file, stream);
    }

    private sealed class UnknownKindOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
    {
        public override IFileSystemStructureLinkInfo GetLinkInfo(string fullName) => base.GetLinkInfo(fullName) ?? new FakeLinkInfo(fullName, null);
        public override Task<IFileSystemStructureLinkInfo?> GetLinkInfoAsync(string fullName) => Task.FromResult<IFileSystemStructureLinkInfo?>(GetLinkInfo(fullName));
    }

    private sealed class InterruptedMoveOperations(FileSystem inner) : ProxyFileSystemOperations(inner)
    {
        public override IFileLinkInfo MoveFile(FileLink source, FileLink destination, bool overwrite)
        {
            base.MoveFile(source, destination, overwrite);
            throw new IOException("The connection was closed.");
        }
        public override async Task<IFileLinkInfo> MoveFileAsync(FileLink source, FileLink destination, bool overwrite)
        {
            await base.MoveFileAsync(source, destination, overwrite);
            throw new IOException("The connection was closed.");
        }
        public override IFileSystemStructureLinkInfo MoveDirectory(DirectoryLink source, DirectoryLink destination)
        {
            base.MoveDirectory(source, destination);
            throw new IOException("The connection was closed.");
        }
        public override async Task<IFileSystemStructureLinkInfo> MoveDirectoryAsync(DirectoryLink source, DirectoryLink destination)
        {
            await base.MoveDirectoryAsync(source, destination);
            throw new IOException("The connection was closed.");
        }
    }
}
