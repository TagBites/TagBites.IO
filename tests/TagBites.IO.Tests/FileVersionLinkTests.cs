using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileVersionLink))]
public class FileVersionLinkTests : UnitTestBase
{
    // No available provider implements IFileSystemHistoryOperations, so the only verifiable behavior is that history access reports as unsupported.

    [Fact]
    public void GetHistoryVersions_UnsupportedFileSystem_ThrowsNotSupportedException()
    {
        var file = GetExistedFile();

        Assert.Throws<NotSupportedException>(() => file.GetHistoryVersions());
    }

    [Fact]
    public async Task GetHistoryVersionsAsync_UnsupportedFileSystem_ThrowsNotSupportedException()
    {
        var file = GetExistedFile();

        await Assert.ThrowsAsync<NotSupportedException>(() => file.GetHistoryVersionsAsync());
    }
}
