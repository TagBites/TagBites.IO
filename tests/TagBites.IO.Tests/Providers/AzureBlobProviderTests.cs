using TagBites.IO.AzureBlob;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (services "azurite"/"azurite-init"):
// docker compose -f docker-compose.tests.yml up -d
internal static class AzureBlobTestServer
{
    // Azurite's well-known development connection string (fixed account name/key, not a secret).
    private const string DefaultConnectionString =
        "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://localhost:10000/devstoreaccount1;";

    public static FileSystem CreateFileSystem()
    {
        var connectionString = Environment.GetEnvironmentVariable("TAGBITES_TEST_AZUREBLOB_CONNECTION_STRING") ?? DefaultConnectionString;
        var containerName = Environment.GetEnvironmentVariable("TAGBITES_TEST_AZUREBLOB_CONTAINER") ?? "test-container";

        return AzureBlobFileSystem.Create(connectionString, containerName);
    }
}

[Trait("Provider", "AzureBlob")]
public class AzureBlobFileLinkTests() : FileLinkTests(AzureBlobTestServer.CreateFileSystem());

[Trait("Provider", "AzureBlob")]
public class AzureBlobDirectoryLinkTests() : DirectoryLinkTests(AzureBlobTestServer.CreateFileSystem());

[Trait("Provider", "AzureBlob")]
public class AzureBlobFileSystemStructureLinkTests() : FileSystemStructureLinkTests(AzureBlobTestServer.CreateFileSystem());
