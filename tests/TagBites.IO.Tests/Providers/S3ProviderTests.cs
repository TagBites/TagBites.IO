using TagBites.IO.S3;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (services "minio"/"minio-init"):
// docker compose -f docker-compose.tests.yml up -d
internal static class S3TestServer
{
    public static FileSystem CreateFileSystem()
    {
        var serviceUrl = Environment.GetEnvironmentVariable("TAGBITES_TEST_S3_SERVICE_URL") ?? "http://localhost:9000";
        var accessKey = Environment.GetEnvironmentVariable("TAGBITES_TEST_S3_ACCESS_KEY") ?? "minioadmin";
        var secretKey = Environment.GetEnvironmentVariable("TAGBITES_TEST_S3_SECRET_KEY") ?? "minioadmin";
        var bucketName = Environment.GetEnvironmentVariable("TAGBITES_TEST_S3_BUCKET") ?? "test-bucket";

        return S3FileSystem.Create(serviceUrl, accessKey, secretKey, bucketName);
    }
}

[Trait("Provider", "S3")]
public class S3FileLinkTests() : FileLinkTests(S3TestServer.CreateFileSystem());

[Trait("Provider", "S3")]
public class S3DirectoryLinkTests() : DirectoryLinkTests(S3TestServer.CreateFileSystem());

[Trait("Provider", "S3")]
public class S3FileSystemStructureLinkTests() : FileSystemStructureLinkTests(S3TestServer.CreateFileSystem());

[Trait("Provider", "S3")]
public class S3ObjectTests() : UnitTestBase(S3TestServer.CreateFileSystem())
{
    [Fact]
    public async Task CreateDirectory_Root_ReturnsRootAsync()
    {
        var info = await DefaultFileSystem.WriteOperationsAsync!.CreateDirectoryAsync(DefaultFileSystem.GetDirectory("/"));

        Assert.Equal("/", info.FullName);
        Assert.True(info.IsDirectory);
    }

    [Fact]
    public void ModifyTime_EveryLookup_IsEqual()
    {
        var parent = GetExistedDirectory();
        var directory = parent.GetDirectory("archive");
        directory.Create();
        var file = parent.GetFile("notes.txt");
        file.WriteAllText("notes");

        Assert.Equal(directory.ModifyTime, DefaultFileSystem.GetDirectory(directory.FullName).ModifyTime);
        Assert.Equal(directory.ModifyTime, Assert.Single(parent.GetDirectories()).ModifyTime);
        Assert.Equal(directory.ModifyTime, Assert.Single(parent.GetDirectories("*", true)).ModifyTime);
        Assert.Equal(file.ModifyTime, Assert.Single(parent.GetFiles()).ModifyTime);
    }
}
