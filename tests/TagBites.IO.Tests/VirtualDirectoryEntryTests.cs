using TagBites.IO.Virtual;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(VirtualDirectoryEntry))]
public class VirtualDirectoryEntryTests
{
    [Fact]
    public void Name_PureVirtualNode_HasNoAliasesAndAnEmptyEntryList()
    {
        var entry = new VirtualDirectoryEntry("a");

        Assert.Equal("a", entry.Name);
        Assert.Empty(entry.Aliases);
        Assert.Empty(entry.Entries);
    }

    [Fact]
    public void NameAndAliasArray_KeepsEveryAlias()
    {
        var entry = new VirtualDirectoryEntry("a", "a1", "a2");

        Assert.Equal(["a1", "a2"], entry.Aliases);
    }

    [Fact]
    public void NameAndAliasList_KeepsEveryAlias()
    {
        var entry = new VirtualDirectoryEntry("a", new List<string> { "a1", "a2" });

        Assert.Equal(["a1", "a2"], entry.Aliases);
    }

    [Fact]
    public void AliasList_IsCopiedIntoAReadOnlyView()
    {
        var aliases = new List<string> { "a1" };
        var entry = new VirtualDirectoryEntry("a", aliases);

        Assert.Throws<NotSupportedException>(() => entry.Aliases.Add("a2"));
    }

    [Fact]
    public void Directory_ExposesItsEntries()
    {
        var directory = new VirtualDirectory
        {
            Entries = { new VirtualDirectoryEntry("child") }
        };

        var entry = new VirtualDirectoryEntry(directory, "a");

        Assert.Equal("a", entry.Name);
        Assert.Single(entry.Entries);
    }

    [Fact]
    public void DirectoryWithAliasArray_KeepsEveryAlias()
    {
        var entry = new VirtualDirectoryEntry(new VirtualDirectory(), "a", "a1", "a2");

        Assert.Equal(["a1", "a2"], entry.Aliases);
    }

    [Fact]
    public void DirectoryWithAliasList_KeepsEveryAlias()
    {
        var entry = new VirtualDirectoryEntry(new VirtualDirectory(), "a", new List<string> { "a1" });

        Assert.Equal(["a1"], entry.Aliases);
    }

    [Fact]
    public void Link_HasNoEntriesOfItsOwn()
    {
        var backing = FileSystem.CreateMemory();

        var entry = new VirtualDirectoryEntry(backing.GetDirectory("/"), "a");

        Assert.Equal("a", entry.Name);
        Assert.Empty(entry.Entries);
    }

    [Fact]
    public void LinkWithAliasArray_KeepsEveryAlias()
    {
        var backing = FileSystem.CreateMemory();

        var entry = new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", "a1", "a2");

        Assert.Equal(["a1", "a2"], entry.Aliases);
    }

    [Fact]
    public void LinkWithAliasList_KeepsEveryAlias()
    {
        var backing = FileSystem.CreateMemory();

        var entry = new VirtualDirectoryEntry(backing.GetDirectory("/"), "a", new List<string> { "a1" });

        Assert.Equal(["a1"], entry.Aliases);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData(null)]
    public void Name_NullOrWhiteSpace_Throws(string? name)
    {
        Assert.Throws<ArgumentException>(() => new VirtualDirectoryEntry(name!));
    }

    [Fact]
    public void EmptyAliasArray_LeavesAliasesEmpty()
    {
        var entry = new VirtualDirectoryEntry("a", []);

        Assert.Empty(entry.Aliases);
    }
}
