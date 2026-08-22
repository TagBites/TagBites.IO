using Xunit;

namespace TagBites.IO.Tests.Providers;

[Trait("Provider", "Memory")]
public class MemoryFileLinkTests() : FileLinkTests(MemoryFileSystem.CreateMemory());

[Trait("Provider", "Memory")]
public class MemoryDirectoryLinkTests() : DirectoryLinkTests(MemoryFileSystem.CreateMemory());

[Trait("Provider", "Memory")]
public class MemoryFileSystemStructureLinkTests() : FileSystemStructureLinkTests(MemoryFileSystem.CreateMemory());

