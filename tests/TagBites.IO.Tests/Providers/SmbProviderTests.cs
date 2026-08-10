using TagBites.IO.Smb;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (service "smb"). SMBLibrary always
// dials port 445, which on Windows belongs to the operating system, so these tests only pass from
// inside the compose network: docker compose -f docker-compose.tests.yml --profile tests run --rm provider-tests
internal static class SmbTestServer
{
    public static FileSystem CreateFileSystem()
    {
        var host = Environment.GetEnvironmentVariable("TAGBITES_TEST_SMB_HOST") ?? "smb";
        var share = Environment.GetEnvironmentVariable("TAGBITES_TEST_SMB_SHARE") ?? "share";
        var user = Environment.GetEnvironmentVariable("TAGBITES_TEST_SMB_USER") ?? "testuser";
        var password = Environment.GetEnvironmentVariable("TAGBITES_TEST_SMB_PASSWORD") ?? "testpass";

        return SmbFileSystem.Create($"smb://{host}/{share}", user, password);
    }
}

[Trait("Provider", "Smb")]
public class SmbFileLinkTests() : FileLinkTests(SmbTestServer.CreateFileSystem());

[Trait("Provider", "Smb")]
public class SmbDirectoryLinkTests() : DirectoryLinkTests(SmbTestServer.CreateFileSystem());

[Trait("Provider", "Smb")]
public class SmbFileSystemStructureLinkTests() : FileSystemStructureLinkTests(SmbTestServer.CreateFileSystem());
