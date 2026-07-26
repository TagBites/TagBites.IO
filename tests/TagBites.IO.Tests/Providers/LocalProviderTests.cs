using Xunit;

namespace TagBites.IO.Tests.Providers;

[Trait("Provider", "Local")]
public class LocalFileLinkTests : FileLinkTests;

[Trait("Provider", "Local")]
public class LocalDirectoryLinkTests : DirectoryLinkTests;

[Trait("Provider", "Local")]
public class LocalFileSystemStructureLinkTests : FileSystemStructureLinkTests;
