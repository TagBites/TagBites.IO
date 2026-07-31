# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Built-in in-memory file system (`FileSystem.CreateMemory()`, optionally named): a full read/write tree held in memory, with permissions and metadata support. Intended for tests and for composing virtual trees without touching a disk.
- Single character wildcard (`?`) in search patterns, next to `*`.
- `FileSystemLinkSynchronizer.SyncFailed`, raised for every failed synchronization attempt. A failure was previously swallowed without a trace, the pair was retried up to ten times and then abandoned silently. The handler receives the source and destination links, the exception, the attempt number and whether another attempt follows. Handlers run on the background synchronization thread, and an exception thrown by a handler is ignored so that it cannot stop the synchronizer.
- A `net5.0` target next to `netstandard2.0` and `netstandard2.1`. The package carries `lib/net5.0`, which every consumer on .NET 5 or newer resolves instead of `lib/netstandard2.1`.

### Fixed
- Listing a directory that does not exist on the local file system threw `InvalidCastException` instead of returning an empty result. `GetFiles`, `GetDirectories` and `GetLinks` now return an empty list, matching every other provider.
- `Move` of a directory onto an existing destination failed instead of merging the two trees.
- `Move` of a directory finalized the parent before its children were transferred, and left the source and destination links stale afterwards.
- A recursive search for a single link type (`GetFiles`, `GetDirectories`) did not descend into subdirectories when the provider did not handle recursion itself.
- `HasEqualContent` treated two files with equal hashes as different, so transfers copied content that was already identical.
- A file version compared against its source file by path instead of by content.
- The exception resolver passed to `Copy`/`Move` was not applied to the write half of a transfer.
- `UpdateMetadata` returned the stale link info instead of the refreshed one.
- The local watcher reported moves incorrectly and could fail during finalization.
- Delete operations scheduled a nested task, and file history operations bypassed the task factory configured in `GlobalFileSystemConfig`.
- A removed `VirtualDirectoryEntry` kept its aliases registered, so re-adding the same alias collided with the removed entry.
- `Name` nullability did not match the operations interface.

### Changed
- `BinaryDataStorageException` can no longer be constructed from outside the library.
- `UpdateMetadata` and `UpdateMetadataAsync` raise `Changing` before the write and `Changed` after it, the same way every other write operation does. Neither event was raised before, so a handler observing a file system missed metadata edits entirely.
- Internal invariant violations throw `InvalidOperationException` instead of a bare `Exception`, and `FileSystemLinkSynchronizer.Add` throws `ArgumentException` naming the `source` parameter when the pair is already registered.

### Removed
- Dead licensing and evaluation code, and the license verify key previously embedded as assembly metadata in every built assembly.
- The unused `HasContent` overload.
- The `TagBites.IO.UI` project, which is no longer part of this repository.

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
- `FileSystemFlags.IsDirectoryAsPrefix`, describing providers where a directory exists only as a prefix of an object key, such as object storage.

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

[Unreleased]: https://github.com/TagBites/TagBites.IO/compare/1.3.13...HEAD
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
