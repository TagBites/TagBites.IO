using TagBites.IO.S3;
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
