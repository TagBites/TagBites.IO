using Xunit;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Providers;

[Trait("Provider", "Local")]
public class LocalFileLinkTests : FileLinkTests
{
    [Fact]
    public async Task GetFileAsync_RelativePath_HasTheSameFullNameAsGetFileAsync()
    {
        var name = ToRelativePath(GetExistedFile().FullName);

        Assert.Equal(DefaultFileSystem.GetFile(name).FullName, (await DefaultFileSystem.GetFileAsync(name)).FullName);
    }
}

[Trait("Provider", "Local")]
public class LocalDirectoryLinkTests : DirectoryLinkTests
{
    protected override bool HasRoot => !OperatingSystem.IsWindows();

    [Fact]
    public async Task GetDirectoryAsync_RelativePath_HasTheSameFullNameAsGetDirectoryAsync()
    {
        var name = ToRelativePath(GetExistedDirectory().FullName);

        Assert.Equal(DefaultFileSystem.GetDirectory(name).FullName, (await DefaultFileSystem.GetDirectoryAsync(name)).FullName);
    }
}

[Trait("Provider", "Local")]
public class LocalFileSystemStructureLinkTests : FileSystemStructureLinkTests;
