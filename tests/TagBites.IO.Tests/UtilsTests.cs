using System.IO;
using System.Text;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", "Utils")]
public class UtilsTests
{
    #region WildcardUtils

    [Theory]
    [InlineData("file.txt", "*", true)]
    [InlineData("file.txt", "*.txt", true)]
    [InlineData("file.txt", "*.log", false)]
    [InlineData("file.txt", "file.???", true)]
    [InlineData("file.txt", "file.??", false)]
    [InlineData("file.txt", "????.txt", true)]
    [InlineData("file.txt", "f*e.t?t", true)]
    [InlineData("file.txt", "file.txt", true)]
    [InlineData("file.txt", "", false)]
    [InlineData("", "*", true)]
    [InlineData("a.b.c", "*.c", true)]
    [InlineData("a.b.c", "a.*", true)]
    public void EqualsWildcard_MatchesExpected(string text, string pattern, bool expected)
    {
        Assert.Equal(expected, WildcardUtils.EqualsWildcard(text, pattern, false));
    }

    [Theory]
    [InlineData("FILE.TXT", "*.txt", true, true)]
    [InlineData("FILE.TXT", "*.txt", false, false)]
    public void EqualsWildcard_HonorsCaseSensitivity(string text, string pattern, bool ignoreCase, bool expected)
    {
        Assert.Equal(expected, WildcardUtils.EqualsWildcard(text, pattern, ignoreCase));
    }

    [Theory]
    [InlineData("a+b.txt", "a+b.txt")]
    [InlineData("a(b).txt", "a(b).txt")]
    [InlineData("a[b].txt", "a[b].txt")]
    [InlineData("a$b.txt", "a$b.txt")]
    public void EqualsWildcard_TreatsRegexCharactersAsLiterals(string text, string pattern)
    {
        // The pattern is escaped before '*' and '?' are translated, so regex metacharacters in a file name match themselves.
        Assert.True(WildcardUtils.EqualsWildcard(text, pattern, false));
    }

    #endregion

    #region HashUtils

    [Fact]
    public void Md5_KnownContent_ReturnsLowerCaseHex()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("abc"));

        var hash = HashUtils.Md5(stream);

        Assert.Equal("900150983cd24fb0d6963f7d28e17f72", hash);
    }

    [Fact]
    public void Md5_EmptyContent_ReturnsEmptyStreamHash()
    {
        using var stream = new MemoryStream();

        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", HashUtils.Md5(stream));
    }

    [Fact]
    public void Md5_SameContent_ReturnsSameHash()
    {
        using var first = new MemoryStream(Encoding.UTF8.GetBytes("content"));
        using var second = new MemoryStream(Encoding.UTF8.GetBytes("content"));

        Assert.Equal(HashUtils.Md5(first), HashUtils.Md5(second));
    }

    #endregion

    #region StringUtils

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ", true)]
    [InlineData("a", true)]
    public void HasContent_MatchesExpected(string? value, bool expected)
    {
        Assert.Equal(expected, value.HasContent());
    }

    #endregion
}
