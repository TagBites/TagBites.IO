using TagBites.IO.WebDav;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (service "webdav"):
// docker compose -f docker-compose.tests.yml up -d
internal static class WebDavTestServer
{
    public static FileSystem CreateFileSystem()
    {
        var address = Environment.GetEnvironmentVariable("TAGBITES_TEST_WEBDAV_ADDRESS") ?? "http://localhost:8081";
        var user = Environment.GetEnvironmentVariable("TAGBITES_TEST_WEBDAV_USER") ?? "testuser";
        var password = Environment.GetEnvironmentVariable("TAGBITES_TEST_WEBDAV_PASSWORD") ?? "testpass";

        return WebDavFileSystem.Create(address, user, password);
    }
}

[Trait("Provider", "WebDav")]
public class WebDavFileLinkTests() : FileLinkTests(WebDavTestServer.CreateFileSystem());

[Trait("Provider", "WebDav")]
public class WebDavDirectoryLinkTests() : DirectoryLinkTests(WebDavTestServer.CreateFileSystem());

[Trait("Provider", "WebDav")]
public class WebDavFileSystemStructureLinkTests() : FileSystemStructureLinkTests(WebDavTestServer.CreateFileSystem());
