using Xunit;

namespace TagBites.IO.Tests.Providers;

[Trait("Provider", "Memory")]
public class MemoryFileLinkTests() : FileLinkTests(FileSystem.CreateMemory());

[Trait("Provider", "Memory")]
public class MemoryDirectoryLinkTests() : DirectoryLinkTests(FileSystem.CreateMemory());

[Trait("Provider", "Memory")]
public class MemoryFileSystemStructureLinkTests() : FileSystemStructureLinkTests(FileSystem.CreateMemory());
