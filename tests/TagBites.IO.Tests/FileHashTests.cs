using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileHash))]
public class FileHashTests
{
    #region Empty

    [Fact]
    [Trait("Category", nameof(FileHash.Empty))]
    public void Empty_Valid_CorrectResult()
    {
        var empty = FileHash.Empty;

        Assert.True(empty.IsEmpty);
        Assert.Null(empty.Value);
        Assert.Equal(FileHashAlgorithm.None, empty.Algorithm);
    }

    #endregion

    #region IsEmpty

    [Fact]
    [Trait("Category", nameof(FileHash.IsEmpty))]
    public void IsEmpty_Empty_TrueResult()
    {
        var empty = new FileHash();

        Assert.True(empty.IsEmpty);
    }
    [Fact]
    [Trait("Category", nameof(FileHash.IsEmpty))]
    public void IsEmpty_NotEmpty_FalseResult()
    {
        var empty = new FileHash(FileHashAlgorithm.Md5, "test");

        Assert.False(empty.IsEmpty);
    }

    #endregion

    #region Constructor

    [Theory]
    [InlineData(FileHashAlgorithm.Sha1)]
    [InlineData(FileHashAlgorithm.Sha256)]
    [InlineData(FileHashAlgorithm.Sha512)]
    [InlineData(FileHashAlgorithm.Md5)]
    [InlineData(FileHashAlgorithm.Crc)]
    public void Constructor_NullOrEmptyValue_ExceptionThrown(FileHashAlgorithm algorithm)
    {
        Assert.Throws<ArgumentException>(() => new FileHash(algorithm, null!));
        Assert.Throws<ArgumentException>(() => new FileHash(algorithm, string.Empty));
    }

    [Theory]
    [InlineData(FileHashAlgorithm.Sha1)]
    [InlineData(FileHashAlgorithm.Sha256)]
    [InlineData(FileHashAlgorithm.Sha512)]
    [InlineData(FileHashAlgorithm.Md5)]
    [InlineData(FileHashAlgorithm.Crc)]
    public void Constructor_Algorithm_Succeeds(FileHashAlgorithm algorithm)
    {
        var fileHash = new FileHash(algorithm, "test");

        Assert.Equal(algorithm, fileHash.Algorithm);
        Assert.Equal("test", fileHash.Value);
    }

    [Fact]
    public void Constructor_AlgorithmNone_NullValue()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, "test");
        Assert.Null(fileHash.Value);
    }

    [Fact]
    public void Constructor_ValueWithDashes_DashesRemoved()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "AB-CD-EF");

        Assert.Equal("abcdef", fileHash.Value);
    }

    [Fact]
    public void Constructor_MixedCaseValue_NormalizedToLower()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "ABCDEF");

        Assert.Equal("abcdef", fileHash.Value);
    }

    #endregion

    #region Equals

    [Fact]
    public void Equals_Null_FalseReturn()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, "test");
        var result = fileHash.Equals(null);

        Assert.False(result);
    }

    [Fact]
    public void Equals_Same_TrueReturn()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, "test");
        var result = fileHash.Equals(fileHash);

        Assert.True(result);
    }

    [Fact]
    public void Equals_SameValues_TrueReturn()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.None, "test");
        var result = fileHash.Equals(fileHash2);

        Assert.True(result);
    }

    [Fact]
    public void Equals_DifferentValue_FalseReturn()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test1");
        var fileHash2 = new FileHash(FileHashAlgorithm.Md5, "test2");

        Assert.False(fileHash.Equals(fileHash2));
    }

    [Fact]
    public void Equals_DifferentAlgorithm_FalseReturn()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.Sha1, "test");

        Assert.False(fileHash.Equals(fileHash2));
    }

    [Fact]
    public void Equals_Object_MatchesTypedEquals()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        object same = new FileHash(FileHashAlgorithm.Md5, "test");
        object other = "not a FileHash";

        Assert.True(fileHash.Equals(same));
        Assert.False(fileHash.Equals(other));
    }

    #endregion

    #region GetHashCode

    [Fact]
    public void GetHashCode_EqualObjects_ReturnsSameHashCode()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.Md5, "test");

        Assert.Equal(fileHash.GetHashCode(), fileHash2.GetHashCode());
    }

    #endregion

    #region ToString
    [Fact]
    public void ToString_IsEmpty_CorrectResult()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, null!);
        var result = fileHash.ToString();

        Assert.Equal("Empty", result);
    }

    [Fact]
    public void ToString_Valid_CorrectResult()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        var result = fileHash.ToString();

        Assert.Equal($"{FileHashAlgorithm.Md5} test", result);
    }

    #endregion

    #region Operators

    // operator ==
    [Fact]
    [Trait("Category", nameof(FileHash.Equals))]
    public void OperatorEquals_Same_TrueResult()
    {
        var fileHash = new FileHash(FileHashAlgorithm.None, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.None, "test");
        var result = fileHash == fileHash2;

        Assert.True(result);
    }

    // operator !=
    [Fact]
    [Trait("Category", nameof(FileHash.Equals))]
    public void OperatorNotEquals_Same_FalseResult()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.Md5, "test");
        var result = fileHash != fileHash2;

        Assert.False(result);
    }

    [Fact]
    [Trait("Category", nameof(FileHash.Equals))]
    public void OperatorNotEquals_NotSame_TrueResult()
    {
        var fileHash = new FileHash(FileHashAlgorithm.Md5, "test");
        var fileHash2 = new FileHash(FileHashAlgorithm.Sha512, "test");
        var result = fileHash != fileHash2;

        Assert.True(result);
    }

    #endregion
}
