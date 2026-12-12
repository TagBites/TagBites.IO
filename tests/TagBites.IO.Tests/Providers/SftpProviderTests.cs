using System.Reflection;
using Renci.SshNet;
using Renci.SshNet.Common;
using TagBites.IO.Sftp;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests.Providers;

// Requires the local test server from docker-compose.tests.yml (service "sftp"):
// docker compose -f docker-compose.tests.yml up -d
internal static class SftpTestServer
{
    private static string Host => Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_HOST") ?? "localhost";
    private static string Port => Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_PORT") ?? "2222";
    private static string User => Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_USER") ?? "testuser";
    private static string Password => Environment.GetEnvironmentVariable("TAGBITES_TEST_SFTP_PASSWORD") ?? "testpass";


    public static FileSystem CreateFileSystem() => SftpFileSystem.Create($"sftp://{Host}:{Port}", User, Password);
    public static SftpClient CreateClient() => new(Host, int.Parse(Port), User, Password);
}

[Trait("Provider", "Sftp")]
public class SftpFileLinkTests() : FileLinkTests(SftpTestServer.CreateFileSystem());

[Trait("Provider", "Sftp")]
public class SftpDirectoryLinkTests() : DirectoryLinkTests(SftpTestServer.CreateFileSystem());

[Trait("Provider", "Sftp")]
public class SftpSymbolicLinkTests() : UnitTestBase(SftpTestServer.CreateFileSystem())
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_SymbolicLink_KeepsTheTargetAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        var file = directory.GetFile("link.txt");
        var link = directory.GetDirectory("link");

        if (async)
        {
            await file.DeleteAsync();
            await link.DeleteAsync(true);
        }
        else
        {
            file.Delete();
            link.Delete(true);
        }

        Assert.Equal(["reports", "target.txt"], GetNames(directory));
        Assert.Equal("notes", directory.GetFile("reports/notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_DirectoryWithSymbolicLinks_KeepsTheTargetsAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        var archive = directory.GetDirectory("archive");
        archive.Create();
        CreateSymbolicLink(directory.FullName + "/target.txt", archive.FullName + "/link.txt");
        CreateSymbolicLink(directory.FullName + "/reports", archive.FullName + "/link");
        CreateSymbolicLink(directory.FullName + "/missing.txt", archive.FullName + "/broken.txt");

        if (async)
            await archive.DeleteAsync(true);
        else
            archive.Delete(true);

        Assert.Equal(["link", "link.txt", "reports", "target.txt"], GetNames(directory));
        Assert.Equal("target", directory.GetFile("target.txt").ReadAllText());
        Assert.Equal("notes", directory.GetFile("reports/notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SymbolicLink_KeepsTheTargetAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        var file = directory.GetFile("link.txt");
        var link = directory.GetDirectory("link");
        directory.GetFile("occupied.txt").WriteAllText("occupied");

        if (async)
        {
            await file.MoveAsync(directory.GetFile("occupied.txt"), true);
            await link.MoveAsync(directory.GetDirectory("moved"));
        }
        else
        {
            file.Move(directory.GetFile("occupied.txt"), true);
            link.Move(directory.GetDirectory("moved"));
        }

        Assert.Equal(["moved", "occupied.txt", "reports", "target.txt"], GetNames(directory));
        Assert.Equal("target", directory.GetFile("occupied.txt").ReadAllText());
        Assert.Equal("notes", directory.GetFile("moved/notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SymbolicLinkWithRelativeTarget_MovesTheLinkAsync(bool async)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("target.txt").WriteAllText("target");
        directory.GetDirectory("archive").Create();
        CreateSymbolicLink("target.txt", directory.FullName + "/link.txt");
        var destination = directory.GetFile("archive/link.txt");

        if (async)
            await directory.GetFile("link.txt").MoveAsync(destination);
        else
            directory.GetFile("link.txt").Move(destination);

        Assert.Equal(["archive", "target.txt"], GetNames(directory));
        Assert.Equal(["link.txt"], GetNames(directory.GetDirectory("archive")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SymbolicLinkOntoItsTarget_KeepsTheContentAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        directory.GetFile("reports/2026/january.txt").WriteAllText("january");
        var file = directory.GetFile("link.txt");
        var link = directory.GetDirectory("link");

        await Assert.ThrowsAsync<IOException>(() => async ? file.MoveAsync(directory.GetFile("target.txt"), true) : Task.Run(() => file.Move(directory.GetFile("target.txt"), true)));
        foreach (var source in new[] { link, link.GetDirectory("2026") })
            await Assert.ThrowsAsync<IOException>(() => async ? source.MoveAsync(directory.GetDirectory("reports"), true) : Task.Run(() => source.Move(directory.GetDirectory("reports"), true)));

        Assert.Equal("target", directory.GetFile("target.txt").ReadAllText());
        Assert.Equal("notes", directory.GetFile("reports/notes.txt").ReadAllText());
        Assert.Equal("january", directory.GetFile("reports/2026/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SymbolicLinkOntoLinkItLeadsThrough_ChangesNothingAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        CreateSymbolicLink("link.txt", directory.FullName + "/first.txt");
        CreateSymbolicLink(directory.FullName + "/target.txt", directory.FullName + "/reports/summary.txt");

        foreach (var (source, destination) in new[] { ("first.txt", "link.txt"), ("reports/summary.txt", "link/summary.txt") })
        {
            await Assert.ThrowsAsync<IOException>(() => async
                ? directory.GetFile(source).MoveAsync(directory.GetFile(destination), true)
                : Task.Run(() => directory.GetFile(source).Move(directory.GetFile(destination), true)));

            Assert.Equal("target", directory.GetFile(source).ReadAllText());
            Assert.Equal("target", directory.GetFile(destination).ReadAllText());
        }

        Assert.Equal(["first.txt", "link", "link.txt", "reports", "target.txt"], GetNames(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_SymbolicLinkFromReadOnlyDirectory_KeepsTheDestinationAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        directory.GetFile("notes.txt").WriteAllText("notes");
        CreateSymbolicLink(directory.FullName + "/target.txt", directory.FullName + "/reports/link.txt");
        using var client = SftpTestServer.CreateClient();
        client.Connect();
        client.ChangePermissions(directory.FullName + "/reports", 555);

        try
        {
            var file = directory.GetFile("reports/link.txt");
            await Assert.ThrowsAsync<SftpPermissionDeniedException>(() => async ? file.MoveAsync(directory.GetFile("notes.txt"), true) : Task.Run(() => file.Move(directory.GetFile("notes.txt"), true)));
        }
        finally
        {
            client.ChangePermissions(directory.FullName + "/reports", 755);
        }

        Assert.Equal("notes", directory.GetFile("notes.txt").ReadAllText());
        Assert.Equal(["link", "link.txt", "notes.txt", "reports", "target.txt"], GetNames(directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_SymbolicLinkIntoTheDestination_KeepsTheContentAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        directory.GetFile("reports/2026/january.txt").WriteAllText("january");
        CreateSymbolicLink(directory.FullName + "/reports/2026", directory.FullName + "/incoming");
        var source = directory.GetDirectory("incoming");
        var destination = directory.GetDirectory("reports");

        await Assert.ThrowsAsync<IOException>(() => SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []));
        Assert.Equal(["2026", "notes.txt"], GetNames(directory.GetDirectory("reports")));
        Assert.Equal("january", directory.GetFile("reports/2026/january.txt").ReadAllText());

        await SyncAsync(async, source, destination, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, [destination.FullName + "/2026"]);
        Assert.Equal(["2026", "january.txt"], GetNames(directory.GetDirectory("reports")));
        Assert.Equal("january", directory.GetFile("reports/2026/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncWith_SymbolicLinkToTheDestination_KeepsTheContentAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();

        await SyncAsync(async, directory.GetDirectory("link"), directory.GetDirectory("reports"), FileSystemSynchronizeMode.OneWayWithRemoveNotExisting, []);

        Assert.Equal("notes", directory.GetFile("reports/notes.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ParentSegmentAfterSymbolicLink_FollowsTheLinkAsync(bool async)
    {
        var directory = GetExistedDirectory();
        directory.GetFile("notes.txt").WriteAllText("other");
        directory.GetFile("data/january.txt").WriteAllText("other");
        directory.GetFile("archive/notes.txt").WriteAllText("notes");
        directory.GetFile("archive/data/january.txt").WriteAllText("january");
        directory.GetDirectory("archive/2026").Create();
        CreateSymbolicLink(directory.FullName + "/archive/2026", directory.FullName + "/link");
        var file = directory.GetFile("link/../notes.txt");
        var source = directory.GetDirectory("link/../data");

        if (async)
        {
            await file.CopyAsync(directory.GetFile("notes.txt"), true);
            await source.SyncWithAsync(directory.GetDirectory("data"), FileSystemSynchronizeMode.OneWay);
            await directory.GetFile("archive/../notes.txt").MoveAsync(directory.GetFile("notes.txt"), true);
        }
        else
        {
            file.Copy(directory.GetFile("notes.txt"), true);
            source.SyncWith(directory.GetDirectory("data"), FileSystemSynchronizeMode.OneWay);
            directory.GetFile("archive/../notes.txt").Move(directory.GetFile("notes.txt"), true);
        }

        Assert.Equal("notes", directory.GetFile("notes.txt").ReadAllText());
        Assert.Equal("january", directory.GetFile("data/january.txt").ReadAllText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LinkedDirectoryWithoutListPermission_FilesCanBeDeletedAndMovedAsync(bool async)
    {
        var directory = CreateDirectoryWithLinks();
        directory.GetFile("reports/january.txt").WriteAllText("january");
        using var client = SftpTestServer.CreateClient();
        client.Connect();
        client.ChangePermissions(directory.FullName + "/reports", 333);

        try
        {
            var file = directory.GetFile("link/notes.txt");
            var movedFile = directory.GetFile("link/january.txt");
            var destination = directory.GetFile("january.txt");

            if (async)
            {
                await file.DeleteAsync();
                await movedFile.MoveAsync(destination);
            }
            else
            {
                file.Delete();
                movedFile.Move(destination);
            }
        }
        finally
        {
            client.ChangePermissions(directory.FullName + "/reports", 755);
        }

        Assert.Equal("january", directory.GetFile("january.txt").ReadAllText());
        Assert.Empty(directory.GetDirectory("reports").GetLinks());
    }

    private DirectoryLink CreateDirectoryWithLinks()
    {
        var directory = GetExistedDirectory();
        directory.GetFile("target.txt").WriteAllText("target");
        directory.GetFile("reports/notes.txt").WriteAllText("notes");
        CreateSymbolicLink(directory.FullName + "/target.txt", directory.FullName + "/link.txt");
        CreateSymbolicLink(directory.FullName + "/reports", directory.FullName + "/link");

        return directory;
    }
    private static void CreateSymbolicLink(string target, string fullName)
    {
        using var client = SftpTestServer.CreateClient();
        client.Connect();

        var session = typeof(SftpClient).GetField("_sftpSession", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(client)!;
        session.GetType().GetMethod("RequestSymLink", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(session, [target, fullName]);
    }
    private static IEnumerable<string> GetNames(DirectoryLink directory) => directory.GetLinks().Select(x => x.Name).Order(StringComparer.Ordinal);
}

[Trait("Provider", "Sftp")]
public class SftpFileSystemStructureLinkTests() : FileSystemStructureLinkTests(SftpTestServer.CreateFileSystem())
{
    // SFTP (protocol v3, used by SSH.NET) has no creation-time attribute at all - only atime/mtime.
    protected override bool SupportsCreationTime => false;
}
