using Xunit;

namespace TagBites.IO.Tests;

public class WildcardSearchTests
{
    [Theory]
    [InlineData("*", "a.txt,ab.txt,b.log,sub")]
    [InlineData("*.txt", "a.txt,ab.txt")]
    [InlineData("a*", "a.txt,ab.txt")]
    [InlineData("*b*", "ab.txt,b.log,sub")]
    [InlineData("nomatch*", "")]
    [InlineData("A.TXT", "a.txt")]
    [InlineData(null, "a.txt,ab.txt,b.log,sub")]
    [InlineData("*.*", "a.txt,ab.txt,b.log")]
    [InlineData("*b*.*", "ab.txt,b.log")]
    [InlineData("a.txt", "a.txt")]
    public void SearchPattern_MatchesExpectedLinks(string? searchPattern, string expected)
    {
        var directory = CreateTree();

        var names = directory.GetLinks(searchPattern).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal);

        Assert.Equal(expected, string.Join(",", names));
    }

    [Theory]
    [InlineData("?.txt", "a.txt")]
    [InlineData("??.txt", "ab.txt")]
    public void SearchPattern_SingleCharacterWildcard_MatchesExpectedLinks(string? searchPattern, string expected)
    {
        var directory = CreateTree();

        var names = directory.GetLinks(searchPattern).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal);

        Assert.Equal(expected, string.Join(",", names));
    }

    [Fact]
    public void SearchPattern_Recursive_MatchesNestedLinks()
    {
        var directory = CreateTree();

        var names = directory.GetFiles("*.txt", true).Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal);

        Assert.Equal("a.txt,ab.txt,deep.txt", string.Join(",", names));
    }

    private static DirectoryLink CreateTree()
    {
        var fileSystem = MemoryFileSystem.CreateMemory();
        var root = fileSystem.GetDirectory("/");

        fileSystem.GetFile("/a.txt").WriteAllText("a");
        fileSystem.GetFile("/ab.txt").WriteAllText("ab");
        fileSystem.GetFile("/b.log").WriteAllText("b");
        fileSystem.GetDirectory("/sub").Create();
        fileSystem.GetFile("/sub/deep.txt").WriteAllText("deep");

        return root;
    }
}
