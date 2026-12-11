using TagBites.IO.Smb;
using TagBites.IO.Tests.Core;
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

[Trait("Provider", "Smb")]
public class SmbNameTests() : UnitTestBase(SmbTestServer.CreateFileSystem())
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Copy_NameWithColon_CallsExceptionResolverAsync(bool async)
    {
        var source = MemoryFileSystem.CreateMemory().GetDirectory("/reports");
        foreach (var name in new[] { "draft.txt", "notes:1.txt", "summary.txt" })
            source.GetFile(name).WriteAllText(name);
        var destination = GetDirectory();
        var failures = new List<string>();

        if (async)
            await source.CopyAsync(destination, true, Resolve);
        else
            source.Copy(destination, true, Resolve);

        Assert.Equal(["notes:1.txt"], failures);
        Assert.Equal(["draft.txt", "summary.txt"], destination.GetFiles().Select(x => x.Name).Order(StringComparer.Ordinal));

        FileSystemExceptionResolveMode Resolve(IFileSystemLink link, IFileSystemLink target, Exception exception, int attempt)
        {
            failures.Add(link.Name);
            return FileSystemExceptionResolveMode.Skip;
        }
    }
}
