# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.1.0] - 2026-12-21

### Added
- `FileSystemFeatures.RootedPaths` and `FileSystemOperationsFeatures.RootedPaths`, which a provider declares when every path resolves against the root, so `x` and `/x` give the same link with a `FullName` that starts with `/`.

### Changed
- `MemoryFileSystem` and the file system of a `VirtualDirectory` declare `RootedPaths`, so every `FullName` starts with `/` and the parent of a top-level link is `Root`. Previously `GetDirectory("x")` returned `x` with no parent.
- A `.` or `..` segment of a path in a file system that declares `RootedPaths` is resolved and stays below the root, so a path can no longer leave the directory mounted in a `VirtualDirectory` and `/reports/..` is the same link as `Root`.
- `GetFile` throws `ArgumentException` for a path that ends with a `.` or `..` segment.
- `Copy`, `Move` and `SyncWith` of a missing directory throw `DirectoryNotFoundException` in a file system with real directories, e.g. the local one. Previously the operation could empty the destination and report success.
- `Delete` called directly on a file system without real directories throws the exception of a failed directory listing, previously it returned without an error and deleted nothing.
- A transfer of a directory into its own subdirectory, or one that would replace or remove a part of the source, throws `IOException`. Previously it did not end or deleted the source.
- On Windows, `SyncWith` to a local directory, and a `Copy` or `Move` that overwrites files there, throw `IOException` when two source names differ only in letter case. Previously one file could overwrite the other.
- `SyncWith` throws `IOException` when the source holds a file and a directory with the same name, previously only one of them was kept.
- `SyncWith` throws `IOException` when a source file would replace a directory that holds an ignored path, previously the directory was deleted.

### Fixed
- In the file system of a `VirtualDirectory`, a name without a leading `/` resolves to the right entry. Previously its first character was dropped.
- `Move` and `Copy` with `overwrite` onto the same file or directory of one `FileSystem` keep the content, also when the path is relative, has a `..` segment, leads through another mount, or differs only in letter case in a storage that ignores it. Previously `Move` deleted the file or directory, and `Copy` deleted the content of the directory.
- `Move` of a file with `overwrite` within one `FileSystem` and one storage replaces the destination, previously the destination was deleted before the move and a failed move lost it. `MoveFile` of a provider has to replace the destination when `overwrite` is `true`, which `TagBites.IO.OneDrive` 2.0.0 does not do.
- `Copy`, `Move` and `SyncWith` of a directory that was created after its link was read no longer delete the content of the destination without copying anything.
- `Move` leaves in the source every item that a conflict or exception resolver skips, previously a file skipped after a failed write was deleted.
- `Move` of a directory to another file system asks the conflict resolver once, previously it asked again after the move and could delete the moved content.
- `FileSystemConflictResolveMode.ChangeSourceName` skips a taken name also when it differs only in letter case or when the destination has no `Parent`, previously it could overwrite the existing file or directory.
- `CopyTo` and `MoveTo` return the link of the new file or directory when its name is changed by the conflict resolver, previously they returned the link of the existing one.
- `CopyTo` and `MoveTo` of a directory whose path ends with a `.` or `..` segment use the name of the directory, or throw `IOException` in a file system that does not resolve the segment. Previously the target was the destination itself or its parent, and `overwrite` deleted the content there.
- `CopyTo` and `MoveTo` of `Root` with `overwrite` replace only the entries with the same name, previously they deleted all other content of the destination.
- `Move` and `MoveTo` of the `Root` of a `MemoryFileSystem` leave an empty `Root`, previously they threw `IndexOutOfRangeException` after the content was moved.
- `CopyAsync`, `MoveAsync` and `SyncWithAsync` of a directory no longer block the caller while a file is copied.
- `CopyAsync` and `MoveAsync` of a directory respect a file written earlier in the same operation, previously two names that differ only in letter case could overwrite each other.
- On Windows, a change of a local file or directory through a device name, e.g. `NUL`, or a name that ends with a dot or a space, throws `IOException`. Previously the content was lost or another file or directory was changed.
- `Move` with `overwrite` in the file system of a `VirtualDirectory` replaces the destination, previously the destination was deleted and the move failed.
- A `FileLink` or `DirectoryLink` in the file system of a `VirtualDirectory` creates the file or directory again after `Delete` or `Move`, previously the first attempt threw `InvalidOperationException`.
- `Delete` of a `FileLink` that names a directory, or of a `DirectoryLink` that names a file, throws `IOException` in the file system of a `VirtualDirectory`, previously it threw `InvalidOperationException`.
- `Copy` between two files of one storage that allows a single open stream, e.g. one Zip archive, no longer blocks.
- `SyncWith` copies to a storage that cannot store the last write time, previously it threw `NotSupportedException` after the first file.
- `SyncWithAsync` with `OneWayWithRemoveNotExisting` copies a file whose name differs only in letter case at the destination, previously the file was deleted there.
- `SyncWith` of a missing file keeps a destination directory with the same name, previously the directory was deleted.
- `SyncWith` creates a missing file whatever a custom comparer returns, and keeps the last write time of a file whose write was skipped.
- `SyncWith` keeps an ignored path that lies inside a removed directory or has the same name as a source entry, and matches ignored paths against both directories. An ignored local path can be relative, and on Windows its letter case does not matter.
- A recursive listing in the file system of a `VirtualDirectory` returns the full path of each entry, previously it left out the directories between the listed directory and the entry.
- On Windows, only the local file system checks a name against the rules of the operating system, e.g. `report:1.txt`. Previously every file system did, and listing a directory with a colon in a name threw an exception.
- On Windows, a name that ends with a dot or a space does not lead to the local file without it through a `VirtualDirectory`, previously it did.
- `Rename` throws `ArgumentException` for a name with `\` in every file system, previously outside Windows the `\` was read as a separator.
- A link to a relative local path keeps its name after a write, a move or a change of attributes, previously the operation finished and then threw an exception.
- A listing of a missing directory in the file system of a `VirtualDirectory` returns no entries, previously it threw `InvalidOperationException`.
- A listing of a local directory given by a relative path returns its entries, previously it threw `InvalidOperationException`.
- `GetRelativeNameTo` returns `null` for a link outside the given directory, previously it returned a part of the name or threw an exception.

## [2.0.0] - 2026-08-23

### Added
- `MemoryFileSystem.CreateMemory()`, an in-memory file system that holds a full read/write tree for as long as the instance lives.
- `FileSystem.Root`, the top directory of the storage, or `null` where the storage has no single top directory, such as the local file system on Windows.
- `FileSystem.Features`, which reports what the storage supports as `FileSystemFeatures` flags.
- `FileSystemLinkSynchronizer.SyncFailed`, raised for every failed synchronization attempt with the pair, the exception, the attempt number and whether another attempt follows. Previously a failing pair was retried up to ten times and then dropped without a trace.
- The `?` wildcard in search patterns, which matches a single character next to `*`.
- `FileSystemLinkWatcher.IsDisposed`.
- A `net5.0` target next to `netstandard2.0` and `netstandard2.1`.

### Changed
- The license is Apache-2.0, previously MIT.
- `FileSystem.Features` replaces `SupportsIsHiddenMetadata`, `SupportsIsReadOnlyMetadata`, `SupportsLastWriteTimeMetadata`, `SupportsWriteOperations`, `SupportsSyncOperations`, `SupportsPermissions` and `SupportsWatcher`.
- A custom provider declares its features through `IFileSystemFeatureSupport` and `FileSystemOperationsFeatures`, which replace `IFileSystemMetadataSupport`. Operations without the interface support no optional feature, previously every metadata attribute was reported as supported.
- Directories are treated as key prefixes unless the provider declares `FileSystemOperationsFeatures.HierarchicalDirectories`, which replaces the `FileSystemFlags.IsDirectoryAsPrefix` constructor argument.
- `VirtualDirectory`, `VirtualDirectoryEntry` and `VirtualFileSystem` live in the `TagBites.IO` namespace, previously `TagBites.IO.Virtual`.
- The operation wrappers are named `AsyncToSync*` and `SyncToAsync*`, previously `AsyncToSynch*` and `SynchToAsync*`.
- `UpdateMetadata` and `UpdateMetadataAsync` raise `Changing` before the write and `Changed` after it, previously neither event was raised.
- Internal invariant violations throw `InvalidOperationException` instead of `Exception`, and `FileSystemLinkSynchronizer.Add` throws `ArgumentException` for a pair that is already registered.
- `VirtualDirectory` entries and `BinaryDataStorageManager` prefixes are matched ignoring case and culture.
- `AsyncLock` and `ProxyStream` are no longer public.
- `BinaryDataStorageException` and `BinaryDataStorageNotFoundException` can no longer be constructed from outside the library.

### Fixed
- Listing a directory that does not exist on the local file system threw `InvalidCastException` instead of returning an empty result.
- `Move` of a directory onto an existing destination failed instead of merging the two trees.
- `Move` of a directory left the source and destination links stale.
- `Copy` and `Move` left the destination link stale after replacing an existing resource.
- A recursive `GetFiles` or `GetDirectories` did not descend into subdirectories when the provider did not handle recursion itself.
- `GetFileAsync` and `GetDirectoryAsync` returned a link with a relative full name when the target did not exist, unlike the synchronous lookups.
- `HasEqualContent` treated two files with equal hashes as different, so transfers copied content that was already identical.
- A file version compared against its source file by path instead of by content.
- The exception resolver passed to `Copy` and `Move` was not applied to the write half of a transfer.
- `UpdateMetadata` returned the stale link info instead of the refreshed one.
- The local watcher reported moves incorrectly and could fail during finalization.
- File history operations bypassed the task factory configured in `GlobalFileSystemConfig`.
- A removed `VirtualDirectoryEntry` kept its aliases registered, so re-adding the same alias collided with the removed entry.
- `VirtualDirectoryEntry` kept the caller's alias array instead of copying it, so a later change to that array affected the entry.
- A watcher kept raising events for up to 50 ms after `Dispose`.
- `FileSystem.Local` reported support for the hidden attribute on Linux, where setting it does nothing.

## [1.3.13] - 2026-03-13

### Changed
- Test-only maintenance, no changes to the shipped library.

## [1.3.12] - 2026-03-13

### Fixed
- Resolving the parent of a missing local path caused a stack overflow.
- An exception raised while handling a temporary file is ignored instead of propagating.

## [1.3.11] - 2024-09-11

### Changed
- `FileSystem.Kind` returns a `KnowFileSystemKind` value instead of a loose string.

## [1.3.10] - 2024-05-27

### Fixed
- The async-to-sync operations wrapper waited on the calling thread, which could deadlock.

## [1.3.9] - 2024-03-23

### Fixed
- Corrections to the file system name and kind introduced in 1.3.8.

## [1.3.8] - 2024-03-21

### Added
- `FileSystem.Name` and `FileSystem.Kind`, so a consumer can tell which storage a link belongs to.

## [1.3.7] - 2024-02-24

### Added
- `FileSystemFlags.DirectoryAsPrefix`, describing providers where a directory exists only as a prefix of an object key, such as object storage.

## [1.3.6] - 2024-02-02

### Fixed
- Incorrect resolution of network paths.

## [1.3.5] - 2024-01-01

### Fixed
- Reading a hash and copying a file on the local file system failed when the file was open in another process.

## [1.3.4] - 2023-11-30

### Fixed
- Incorrect resolution of Unix paths.

## [1.3.3] - 2023-10-14

### Added
- Custom paths and directory separators, so a provider can define its own path syntax.

### Performance
- Faster `CorrectPath`.

## [1.3.2] - 2023-10-03

### Fixed
- The local file system no longer treats the read-only attribute of a directory as a write restriction, because Windows does not either.

## [1.3.1] - 2023-07-26

### Added
- Source link extraction from a virtual file link (`VirtualFileSystem.TryExtractSourceLink`).

## [1.3.0] - 2023-06-28

### Added
- Proxy file system link with caching of the inner link.
- `AsyncLock`.

### Fixed
- A proxy file system did not dispose its inner file system.
- The delayed write stream was not marked read-only when it should be.
- An exception from deleting the temporary file of `DelayWriteStream` was not ignored.

## [1.2.1] - 2023-05-16

### Fixed
- A stream was queried for its length without checking whether it supports it.

## [1.2.0] - 2023-02-16

### Added
- Virtual file system: `VirtualDirectory` and `VirtualDirectoryEntry` compose links from several file systems into one logical tree.
- Async variants of refresh and of getting a link, file or directory, including from a directory.
- Link info is loaded during async operations instead of falling back to a synchronous read.

### Changed
- `OpenRead` replaces `Read`, and direct operations gained async counterparts.
- Nullable reference types enabled.

## [1.1.1] - 2023-01-14

### Fixed
- Renaming a directory link used the wrong underlying call.
- Async methods did not use `ConfigureAwait(false)`.

## [1.1.0] - 2021-10-23

### Added
- `OpenWrite`, with `CreateNew` merged into the write path.
- Methods to read all bytes.
- A method that creates a new file and throws when it already exists.

### Changed
- The operations interfaces were split into a finer structure, and the wrappers around them simplified.
- The `Supports*` properties were renamed.

## [1.0.3] - 2021-07-23

### Added
- First tagged release. Unified `FileSystem` API over the local disk with copy, move, synchronization and file history, metadata support flags, asynchronous operation wrappers, a link bag with preferred storage, ignored paths for synchronization, Win32 wildcards and a disposable `FileSystem`.

[2.1.0]: https://github.com/TagBites/TagBites.IO/compare/2.0.0...2.1.0
[2.0.0]: https://github.com/TagBites/TagBites.IO/compare/1.3.13...2.0.0
[1.3.13]: https://github.com/TagBites/TagBites.IO/compare/1.3.12...1.3.13
[1.3.12]: https://github.com/TagBites/TagBites.IO/compare/1.3.11...1.3.12
[1.3.11]: https://github.com/TagBites/TagBites.IO/compare/1.3.10...1.3.11
[1.3.10]: https://github.com/TagBites/TagBites.IO/compare/1.3.9...1.3.10
[1.3.9]: https://github.com/TagBites/TagBites.IO/compare/1.3.8...1.3.9
[1.3.8]: https://github.com/TagBites/TagBites.IO/compare/1.3.7...1.3.8
[1.3.7]: https://github.com/TagBites/TagBites.IO/compare/1.3.6...1.3.7
[1.3.6]: https://github.com/TagBites/TagBites.IO/compare/1.3.5...1.3.6
[1.3.5]: https://github.com/TagBites/TagBites.IO/compare/1.3.4...1.3.5
[1.3.4]: https://github.com/TagBites/TagBites.IO/compare/1.3.3...1.3.4
[1.3.3]: https://github.com/TagBites/TagBites.IO/compare/1.3.2...1.3.3
[1.3.2]: https://github.com/TagBites/TagBites.IO/compare/1.3.1...1.3.2
[1.3.1]: https://github.com/TagBites/TagBites.IO/compare/1.3.0...1.3.1
[1.3.0]: https://github.com/TagBites/TagBites.IO/compare/1.2.1...1.3.0
[1.2.1]: https://github.com/TagBites/TagBites.IO/compare/1.2.0...1.2.1
[1.2.0]: https://github.com/TagBites/TagBites.IO/compare/1.1.1...1.2.0
[1.1.1]: https://github.com/TagBites/TagBites.IO/compare/1.1.0...1.1.1
[1.1.0]: https://github.com/TagBites/TagBites.IO/compare/1.0.3...1.1.0
[1.0.3]: https://github.com/TagBites/TagBites.IO/releases/tag/1.0.3
