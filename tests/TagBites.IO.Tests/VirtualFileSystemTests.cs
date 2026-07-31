using System.Globalization;
using System.IO;
using TagBites.IO.Virtual;
using Xunit;

namespace TagBites.IO.Tests;

public class VirtualFileSystemTests
{
    [Fact]
    public void ToDirectory_MountedDirectory_ReadsBackingContent()
    {
        var backing = FileSystem.CreateMemory();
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
        var backing = FileSystem.CreateMemory();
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
        var backing = FileSystem.CreateMemory();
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
        var backing1 = FileSystem.CreateMemory();
        var backing2 = FileSystem.CreateMemory();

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
        var backing = FileSystem.CreateMemory();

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
        var backing = FileSystem.CreateMemory();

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
        // VirtualDirectory.IsReadOnly is always true, so nothing can be created directly under a virtual (non-mounted) directory - only inside an actual mounted subtree.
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
        var backing = FileSystem.CreateMemory();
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
        Assert.Equal(backing, source!.FileSystem);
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
        var backing = FileSystem.CreateMemory();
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
        var backing = FileSystem.CreateMemory();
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
        virtualDirectory.EntriesResolve += (_, e) => resolveCount++;

        var root = virtualDirectory.ToDirectory();
        root.GetFiles();
        root.GetFiles();

        virtualDirectory.NeedRefresh();
        root.GetFiles();

        Assert.Equal(2, resolveCount);
    }

    [Fact]
    public void ToDirectory_TurkishCulture_ResolvesNameCaseInsensitively()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            var backing = FileSystem.CreateMemory();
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
        var backing = FileSystem.CreateMemory();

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
        var backing = FileSystem.CreateMemory();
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
}
