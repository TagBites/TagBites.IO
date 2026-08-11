using System.Globalization;
using System.Text;
using TagBites.IO.Storages;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(BinaryDataStorageManager))]
public class BinaryDataStorageTests
{
    [Theory]
    [InlineData("")]
    [InlineData("files")]
    [InlineData("files:/")]
    [InlineData("://")]
    [InlineData("fi les://")]
    [InlineData("fi.les://")]
    public void RegisterStorage_InvalidPrefix_ThrowsArgumentException(string prefix)
    {
        var manager = new BinaryDataStorageManager();

        Assert.Throws<ArgumentException>(() => manager.RegisterStorage(prefix, new FakeBinaryDataStorage()));
    }

    [Theory]
    [InlineData("files://")]
    [InlineData("my-files://")]
    [InlineData("my_files://")]
    [InlineData("files2://")]
    public void RegisterStorage_ValidPrefix_AddsStorage(string prefix)
    {
        var manager = new BinaryDataStorageManager();

        manager.RegisterStorage(prefix, new FakeBinaryDataStorage());

        Assert.Single(manager.Storages);
        Assert.Equal(prefix, manager.Storages[0].Prefix);
    }

    [Fact]
    public void RegisterStorage_NullStorage_ThrowsArgumentNullException()
    {
        var manager = new BinaryDataStorageManager();

        Assert.Throws<ArgumentNullException>(() => manager.RegisterStorage("files://", null!));
    }

    [Fact]
    public void RegisterStorage_DuplicatePrefixIgnoringCase_ThrowsArgumentException()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<ArgumentException>(() => manager.RegisterStorage("FILES://", new FakeBinaryDataStorage()));
    }

    [Fact]
    public void RegisterStorage_UpperCasePrefix_IsStoredLowerCase()
    {
        var manager = new BinaryDataStorageManager();

        manager.RegisterStorage("FILES://", new FakeBinaryDataStorage());

        Assert.Equal("files://", manager.Storages[0].Prefix);
        Assert.Equal("files", manager.Storages[0].Code);
    }

    [Fact]
    public void Storages_AfterRegistration_IsReadOnly()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.True(manager.Storages.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => manager.Storages.Add(manager.Storages[0]));
    }

    [Fact]
    public void Storages_NoRegistration_IsEmpty()
    {
        var manager = new BinaryDataStorageManager();

        Assert.Empty(manager.Storages);
    }

    [Fact]
    public void Read_KnownPrefix_PassesPathWithoutPrefixToStorage()
    {
        var storage = new FakeBinaryDataStorage
        {
            Contents = { ["a/b.txt"] = "content" }
        };
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        using var stream = manager.Read("files://a/b.txt");

        Assert.Equal("content", ReadAllText(stream));
    }

    [Fact]
    public void Read_UnknownPrefix_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.Read("other://a.txt"));
    }

    [Fact]
    public void Read_NoStorages_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.Read("files://a.txt"));
    }

    [Fact]
    public void Read_Resource_UsesResourceContentPath()
    {
        var storage = new FakeBinaryDataStorage
        {
            Contents = { ["a.txt"] = "content" }
        };
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        using var stream = manager.Read(new FakeFileResourceLink { ContentPath = "files://a.txt" });

        Assert.Equal("content", ReadAllText(stream));
    }

    [Fact]
    public void Read_ResourceWithoutContentPath_ThrowsInvalidOperationException()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<InvalidOperationException>(() => manager.Read(new FakeFileResourceLink()));
    }

    [Fact]
    public void Delete_KnownPrefix_RemovesFromStorage()
    {
        var storage = new FakeBinaryDataStorage
        {
            Contents = { ["a.txt"] = "content" }
        };
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        var deleted = manager.Delete("files://a.txt");

        Assert.True(deleted);
        Assert.Empty(storage.Contents);
    }

    [Fact]
    public void Delete_MissingContent_ReturnsFalse()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.False(manager.Delete("files://a.txt"));
    }

    [Fact]
    public void Delete_UnknownPrefix_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.Delete("other://a.txt"));
    }

    [Fact]
    public void Delete_Resource_UsesResourceContentPath()
    {
        var storage = new FakeBinaryDataStorage
        {
            Contents = { ["a.txt"] = "content" }
        };
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        var deleted = manager.Delete(new FakeFileResourceLink { ContentPath = "files://a.txt" });

        Assert.True(deleted);
        Assert.Empty(storage.Contents);
    }

    [Fact]
    public void Delete_ResourceWithoutContentPath_ThrowsInvalidOperationException()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<InvalidOperationException>(() => manager.Delete(new FakeFileResourceLink()));
    }

    [Fact]
    public void Delete_ResourceWithUnknownPrefix_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.Delete(new FakeFileResourceLink { ContentPath = "other://a.txt" }));
    }

    [Fact]
    public void Write_SingleStorage_ReturnsPathWithPrefix()
    {
        var storage = new FakeBinaryDataStorage();
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        var path = manager.Write(new FakeFileResourceLink { Extension = ".txt" }, ToStream("content"));

        Assert.StartsWith("files://", path);
        Assert.Equal("content", ReadAllText(manager.Read(path)));
    }

    [Fact]
    public void Write_StorageReturnsPrefixedPath_DoesNotPrefixTwice()
    {
        var storage = new FakeBinaryDataStorage { PathPrefix = "files://" };
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        var path = manager.Write(new FakeFileResourceLink { Extension = ".txt" }, ToStream("content"));

        Assert.Equal("files://", path[.."files://".Length]);
        Assert.DoesNotContain("files://files://", path);
    }

    [Fact]
    public void Write_PassesResourceExtensionToStorage()
    {
        var storage = new FakeBinaryDataStorage();
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        manager.Write(new FakeFileResourceLink { Extension = ".png" }, ToStream("content"));

        Assert.Equal(".png", storage.LastExtension);
    }

    [Fact]
    public void Write_NoStorages_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.Write(new FakeFileResourceLink(), ToStream("content")));
    }

    [Fact]
    public void Write_ResourceAlreadyInSecondStorage_WritesToThatStorage()
    {
        var first = new FakeBinaryDataStorage();
        var second = new FakeBinaryDataStorage();
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("first://", first);
        manager.RegisterStorage("second://", second);

        var path = manager.Write(new FakeFileResourceLink { ContentPath = "second://a.txt", Extension = ".txt" }, ToStream("content"));

        Assert.StartsWith("second://", path);
        Assert.Empty(first.Contents);
        Assert.Single(second.Contents);
    }

    [Fact]
    public void GetCurrentStorage_EmptyContentPath_ReturnsNull()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Null(manager.GetCurrentStorage(new FakeFileResourceLink()));
    }

    [Fact]
    public void GetCurrentStorage_KnownPrefix_ReturnsMatchingStorage()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("first://", new FakeBinaryDataStorage());
        manager.RegisterStorage("second://", new FakeBinaryDataStorage());

        var info = manager.GetCurrentStorage(new FakeFileResourceLink { ContentPath = "second://a.txt" });

        Assert.Equal("second://", info!.Prefix);
    }

    [Fact]
    public void GetCurrentStorage_UnknownPrefix_ThrowsStorageNotFound()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", new FakeBinaryDataStorage());

        Assert.Throws<BinaryDataStorageNotFoundException>(() => manager.GetCurrentStorage(new FakeFileResourceLink { ContentPath = "other://a.txt" }));
    }

    [Fact]
    public void GetPreferredStorage_NoContentPath_ReturnsFirstRegistered()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("first://", new FakeBinaryDataStorage());
        manager.RegisterStorage("second://", new FakeBinaryDataStorage());

        var info = manager.GetPreferredStorage(new FakeFileResourceLink());

        Assert.Equal("first://", info!.Prefix);
    }

    [Fact]
    public void GetPreferredStorage_UnknownPrefix_ReturnsFirstRegistered()
    {
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("first://", new FakeBinaryDataStorage());

        var info = manager.GetPreferredStorage(new FakeFileResourceLink { ContentPath = "other://a.txt" });

        Assert.Equal("first://", info!.Prefix);
    }

    [Fact]
    public void GetPreferredStorage_NoStorages_ReturnsNull()
    {
        var manager = new BinaryDataStorageManager();

        Assert.Null(manager.GetPreferredStorage(new FakeFileResourceLink()));
    }

    [Fact]
    public void RegisterStorage_TurkishCulture_PrefixDoesNotDependOnCulture()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            var manager = new BinaryDataStorageManager();
            manager.RegisterStorage("FILES://", new FakeBinaryDataStorage());

            Assert.Equal("files://", manager.Storages[0].Prefix);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Read_ContentPathWithDifferentPrefixCasing_FindsTheStorage()
    {
        var storage = new FakeBinaryDataStorage();
        var manager = new BinaryDataStorageManager();
        manager.RegisterStorage("files://", storage);

        var path = manager.Write(new FakeFileResourceLink { Extension = ".txt" }, ToStream("content"));
        var rePrefixed = "FILES://" + path["files://".Length..];

        Assert.Equal("content", ReadAllText(manager.Read(rePrefixed)));
    }

    private static MemoryStream ToStream(string content) => new(Encoding.UTF8.GetBytes(content));
    private static string ReadAllText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private sealed class FakeBinaryDataStorage : IBinaryDataStorage
    {
        private int _counter;

        public Dictionary<string, string> Contents { get; } = new();
        public string PathPrefix { get; init; } = string.Empty;
        public string? LastExtension { get; private set; }

        public Stream Read(string contentPath)
        {
            var key = contentPath.StartsWith(PathPrefix) ? contentPath[PathPrefix.Length..] : contentPath;
            return ToStream(Contents[key]);
        }
        public string Write(string? extension, Stream stream)
        {
            LastExtension = extension;

            var key = $"item{++_counter}{extension}";
            Contents[key] = ReadAllText(stream);

            return PathPrefix + key;
        }
        public bool Delete(string contentPath)
        {
            var key = contentPath.StartsWith(PathPrefix) ? contentPath[PathPrefix.Length..] : contentPath;
            return Contents.Remove(key);
        }
    }

    private sealed class FakeFileResourceLink : IFileResourceLink
    {
        public string? ContentPath { get; init; }
        public string? Extension { get; init; }

        public string FullName => "/fake" + Extension;
        public string Name => "fake" + Extension;
        public string NameWithoutExtension => "fake";

        public FileSystem FileSystem => throw new NotSupportedException();
        public FileSystemLinkType Type => FileSystemLinkType.File;
        public FileSystemLinkBag Bag => throw new NotSupportedException();
        public bool Exists => throw new NotSupportedException();
        public DateTime? CreationTime => throw new NotSupportedException();
        public DateTime? ModifyTime => throw new NotSupportedException();
        public bool IsReadOnly => throw new NotSupportedException();
        public bool CanRead => throw new NotSupportedException();
        public bool CanWrite => throw new NotSupportedException();
        public FileHash Hash => throw new NotSupportedException();
        public long Length => throw new NotSupportedException();

        public void Delete() => throw new NotSupportedException();
        public Task DeleteAsync() => throw new NotSupportedException();
        public void LoadInfo() => throw new NotSupportedException();
        public Task LoadInfoAsync() => throw new NotSupportedException();
        public void RefreshInfo() => throw new NotSupportedException();
        public Task RefreshInfoAsync() => throw new NotSupportedException();
        public void DemandReadAccess() => throw new NotSupportedException();
        public void Refresh() => throw new NotSupportedException();
        public Stream Read() => throw new NotSupportedException();
        public Task<Stream> ReadAsync() => throw new NotSupportedException();
        public bool HasEqualContent(IFileResourceLink other) => throw new NotSupportedException();
        public Task<bool> HasEqualContentAsync(IFileResourceLink other) => throw new NotSupportedException();
    }
}
