using TagBites.IO.Zip;
using Xunit;
using File = System.IO.File;
using Path = System.IO.Path;

namespace TagBites.IO.Tests.Providers;

internal static class ZipTestArchive
{
    public static string CreatePath() => Path.Combine(Path.GetTempPath(), $"tagbites-io-tests-{Guid.NewGuid():N}.zip");

    public static void Delete(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}

[Trait("Provider", "Zip")]
public class ZipFileLinkTests : FileLinkTests
{
    private readonly string _archivePath;

    public ZipFileLinkTests() : this(ZipTestArchive.CreatePath()) { }
    private ZipFileLinkTests(string archivePath) : base(ZipFileSystem.Create(archivePath)) => _archivePath = archivePath;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        ZipTestArchive.Delete(_archivePath);
    }
}

[Trait("Provider", "Zip")]
public class ZipDirectoryLinkTests : DirectoryLinkTests
{
    private readonly string _archivePath;

    public ZipDirectoryLinkTests() : this(ZipTestArchive.CreatePath()) { }
    private ZipDirectoryLinkTests(string archivePath) : base(ZipFileSystem.Create(archivePath)) => _archivePath = archivePath;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        ZipTestArchive.Delete(_archivePath);
    }
}

[Trait("Provider", "Zip")]
public class ZipFileSystemStructureLinkTests : FileSystemStructureLinkTests
{
    private readonly string _archivePath;

    public ZipFileSystemStructureLinkTests() : this(ZipTestArchive.CreatePath()) { }
    private ZipFileSystemStructureLinkTests(string archivePath) : base(ZipFileSystem.Create(archivePath)) => _archivePath = archivePath;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        ZipTestArchive.Delete(_archivePath);
    }
}
