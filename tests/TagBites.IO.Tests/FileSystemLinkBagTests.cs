using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemLinkBag))]
public class FileSystemLinkBagTests
{
    [Fact]
    public void Indexer_UnsetKey_ReturnsNull()
    {
        var bag = new FileSystemLinkBag();

        Assert.Null(bag["missing"]);
    }

    [Fact]
    public void Indexer_SetThenGet_ReturnsValue()
    {
        var bag = new FileSystemLinkBag
        {
            ["key"] = "value"
        };

        Assert.Equal("value", bag["key"]);
    }

    [Fact]
    public void Indexer_Overwrite_ReturnsNewValue()
    {
        var bag = new FileSystemLinkBag
        {
            ["key"] = "first",
            ["key"] = "second"
        };

        Assert.Equal("second", bag["key"]);
    }

    [Fact]
    public void Indexer_SetNull_RemovesKey()
    {
        var bag = new FileSystemLinkBag
        {
            ["key"] = "value",
            ["key"] = null
        };

        Assert.Null(bag["key"]);
    }

    [Fact]
    public void Indexer_SetNullOnUnsetKey_DoesNotThrow()
    {
        var bag = new FileSystemLinkBag
        {
            ["missing"] = null
        };

        Assert.Null(bag["missing"]);
    }

    [Fact]
    public void Indexer_MultipleKeys_AreIndependent()
    {
        var bag = new FileSystemLinkBag
        {
            ["a"] = 1,
            ["b"] = 2
        };

        Assert.Equal(1, bag["a"]);
        Assert.Equal(2, bag["b"]);
    }

    [Fact]
    public void Indexer_StoresArbitraryObjectTypes()
    {
        var bag = new FileSystemLinkBag();
        var value = new object();

        bag["key"] = value;

        Assert.Same(value, bag["key"]);
    }
}
