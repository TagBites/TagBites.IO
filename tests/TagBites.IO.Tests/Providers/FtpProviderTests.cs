using FluentFTP;
using TagBites.IO.Ftp;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (service "ftp"):
// docker compose -f docker-compose.tests.yml up -d
internal static class FtpTestServer
{
    public static FileSystem CreateFileSystem()
    {
        var host = Environment.GetEnvironmentVariable("TAGBITES_TEST_FTP_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("TAGBITES_TEST_FTP_PORT") ?? "2100";
        var user = Environment.GetEnvironmentVariable("TAGBITES_TEST_FTP_USER") ?? "testuser";
        var password = Environment.GetEnvironmentVariable("TAGBITES_TEST_FTP_PASSWORD") ?? "testpass";

        var config = new FtpConnectionConfig($"ftp://{host}:{port}", user, password)
        {
            // The local test server has no TLS certificate configured.
            EncryptionMode = FtpEncryptionMode.None
        };
        return FtpFileSystem.Create(config);
    }
}

[Trait("Provider", "Ftp")]
public class FtpFileLinkTests() : FileLinkTests(FtpTestServer.CreateFileSystem())
{
    // FluentFTP rejects '%' in paths as URL-encoded injection, unless SanitizerMode is relaxed.
    protected override bool SupportsPercentInNames => false;
}

[Trait("Provider", "Ftp")]
public class FtpDirectoryLinkTests() : DirectoryLinkTests(FtpTestServer.CreateFileSystem())
{
    protected override bool SupportsPercentInNames => false;
}

[Trait("Provider", "Ftp")]
public class FtpFileSystemStructureLinkTests() : FileSystemStructureLinkTests(FtpTestServer.CreateFileSystem())
{
    // vsftpd doesn't support the MFMT command for directories, only files.
    protected override bool SupportsDirectoryLastWriteTime => false;
}
