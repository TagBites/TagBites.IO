using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using TagBites.IO.AzureBlob;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (services "azurite"/"azurite-init"):
// docker compose -f docker-compose.tests.yml up -d
internal static class AzureBlobTestServer
{
    // Azurite's well-known development connection string (fixed account name/key, not a secret).
    private const string DefaultConnectionString =
        "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://localhost:10000/devstoreaccount1;";

    private static string ConnectionString => Environment.GetEnvironmentVariable("TAGBITES_TEST_AZUREBLOB_CONNECTION_STRING") ?? DefaultConnectionString;
    private static string ContainerName => Environment.GetEnvironmentVariable("TAGBITES_TEST_AZUREBLOB_CONTAINER") ?? "test-container";


    public static FileSystem CreateFileSystem() => AzureBlobFileSystem.Create(ConnectionString, ContainerName);
    public static FileSystem CreateFileSystem(BlobContainerSasPermissions permissions)
    {
        var address = new BlobContainerClient(ConnectionString, ContainerName).GenerateSasUri(permissions, DateTimeOffset.UtcNow.AddHours(1));
        var serviceAddress = address.GetLeftPart(UriPartial.Path)[..^(ContainerName.Length + 1)];

        return AzureBlobFileSystem.Create($"BlobEndpoint={serviceAddress};SharedAccessSignature={address.Query.TrimStart('?')}", ContainerName);
    }
}

[Trait("Provider", "AzureBlob")]
public class AzureBlobFileLinkTests() : FileLinkTests(AzureBlobTestServer.CreateFileSystem());

[Trait("Provider", "AzureBlob")]
public class AzureBlobDirectoryLinkTests() : DirectoryLinkTests(AzureBlobTestServer.CreateFileSystem());

[Trait("Provider", "AzureBlob")]
public class AzureBlobFileSystemStructureLinkTests() : FileSystemStructureLinkTests(AzureBlobTestServer.CreateFileSystem());

[Trait("Provider", "AzureBlob")]
public class AzureBlobObjectTests() : UnitTestBase(AzureBlobTestServer.CreateFileSystem())
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetLinks_FileAndDirectoryWithTheSameName_ListsBoth(bool recursive)
    {
        var parent = GetDirectory();
        parent.GetFile("v1.2").WriteAllText("version");
        parent.GetFile("v1.2/notes.txt").WriteAllText("notes");

        Assert.Equal(["v1.2"], parent.GetDirectories("*", recursive).Select(x => x.Name));
        Assert.Equal(recursive ? ["notes.txt", "v1.2"] : ["v1.2"], parent.GetFiles("*", recursive).Select(x => x.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void WriteAllText_SignatureWithoutListPermission_WritesNewFile()
    {
        const BlobContainerSasPermissions permissions = BlobContainerSasPermissions.Read | BlobContainerSasPermissions.Create | BlobContainerSasPermissions.Write | BlobContainerSasPermissions.Delete;
        var directory = AzureBlobTestServer.CreateFileSystem(permissions).GetDirectory(GetDirectory().FullName);

        directory.GetFile("notes.txt").WriteAllText("notes");
        directory.GetFile("notes.txt").Copy(directory.GetFile("summary"));
        directory.GetFile("report.txt").Delete();

        Assert.Equal("notes", directory.GetFile("summary").ReadAllText());
        Assert.False(directory.GetFile("report.txt").Exists);
    }
}
