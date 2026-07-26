using TagBites.IO.Sftp;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (service "sftp"):
// docker compose -f docker-compose.tests.yml up -d
internal static class SftpTestServer
{
    public static FileSystem CreateFileSystem()
    {
        var host = Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_PORT") ?? "2222";
        var user = Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_USER") ?? "testuser";
        var password = Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_PASSWORD") ?? "testpass";

        return SftpFileSystem.Create($"sftp://{host}:{port}", user, password);
    }
}

[Trait("Provider", "Sftp")]
public class SftpFileLinkTests() : FileLinkTests(SftpTestServer.CreateFileSystem());

[Trait("Provider", "Sftp")]
public class SftpDirectoryLinkTests() : DirectoryLinkTests(SftpTestServer.CreateFileSystem());

[Trait("Provider", "Sftp")]
public class SftpFileSystemStructureLinkTests() : FileSystemStructureLinkTests(SftpTestServer.CreateFileSystem());
