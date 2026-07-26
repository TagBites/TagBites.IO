# TagBites.IO

Lightweight, unified file system API for .NET. Read, write, copy, move, sync and version files the same way whether they live on the local disk, an in-memory virtual tree, or any other TagBites.IO-supported storage (FTP, SFTP, SMB, WebDAV, HTTP, ZIP, Dropbox, OneDrive, Google Cloud Storage, Azure Blob Storage, S3, ...).

The `FileSystem` API stays the same when the underlying storage changes - local disk in development, S3 or FTP in production - so the rest of the code does not change.

## Install

```
dotnet add package TagBites.IO
```

Local disk, an in-memory file system, and a virtual composed tree are built in. Remote storages ship as separate packages that plug into the same API:

| Package | Storage |
|---|---|
| [TagBites.IO.Ftp](https://github.com/TagBites/TagBites.IO.Ftp) | FTP/FTPS |
| [TagBites.IO.Sftp](https://github.com/TagBites/TagBites.IO.Sftp) | SFTP |
| [TagBites.IO.Smb](https://github.com/TagBites/TagBites.IO.Smb) | SMB/CIFS network shares |
| [TagBites.IO.WebDav](https://github.com/TagBites/TagBites.IO.WebDav) | WebDAV |
| [TagBites.IO.Http](https://github.com/TagBites/TagBites.IO.Http) | Read-only HTTP |
| [TagBites.IO.Zip](https://github.com/TagBites/TagBites.IO.Zip) | ZIP archives |
| [TagBites.IO.Dropbox](https://github.com/TagBites/TagBites.IO.Dropbox) | Dropbox |
| [TagBites.IO.OneDrive](https://github.com/TagBites/TagBites.IO.OneDrive) | OneDrive (Microsoft Graph) |
| [TagBites.IO.Google](https://github.com/TagBites/TagBites.IO.Google) | Google Cloud Storage |
| [TagBites.IO.AzureBlob](https://github.com/TagBites/TagBites.IO.AzureBlob) | Azure Blob Storage |
| [TagBites.IO.S3](https://github.com/TagBites/TagBites.IO.S3) | Amazon S3 / S3-compatible storage (e.g. Cloudflare R2) |
| [TagBites.IO.WinDrive](https://github.com/TagBites/TagBites.IO.WinDrive) | Mount any of the above as a Windows drive letter (Dokan) |

## Usage

```csharp
using TagBites.IO;

// Built-in: local disk
var fs = FileSystem.Local;

// Or an in-memory file system, useful for tests
// var fs = FileSystem.CreateMemory();

var directory = fs.GetDirectory("/some/folder");
directory.Create();

var file = fs.GetFile("/some/folder/file.txt");
file.WriteAllText("Hello world!");

var content = file.ReadAllText(); // "Hello world!"

foreach (var f in directory.GetFiles(recursive: true))
    Console.WriteLine(f.FullName);
```

Every provider package (`TagBites.IO.Ftp`, `TagBites.IO.S3`, ...) exposes the same shape - a static `Create(...)` method returning a `FileSystem` - so the code above works unchanged regardless of the storage:

```csharp
using TagBites.IO.Ftp;

var fs = FtpFileSystem.Create("ftp.example.com", "user", "password");
var file = fs.GetFile("/reports/2024/summary.csv");
```

### Copy, move and sync

```csharp
using TagBites.IO;

sourceFile.Copy(destinationFile, overwrite: true);
sourceDirectory.Move(destinationDirectory);

sourceDirectory.SyncWith(destinationDirectory, FileSystemSynchronizeMode.OneWayWithRemoveNotExisting);
```

### Async

Every read/write operation has an async counterpart (`ReadAllTextAsync`, `WriteAllTextAsync`, `CopyAsync`, `SyncWithAsync`, ...).

### Composing storages into a virtual tree

The `VirtualDirectory` and `VirtualDirectoryEntry` types (`IO/Virtual`) mount links from several file systems - local, FTP, ZIP, cloud storage - as entries of a single logical directory tree, so consumers only ever see one `FileSystem`.

## License

See [https://www.tagbites.com/io](https://www.tagbites.com/io) for licensing terms.
