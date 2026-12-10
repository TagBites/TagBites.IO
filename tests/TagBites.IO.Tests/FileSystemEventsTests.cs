using TagBites.IO.Tests.Core;
using TagBites.IO.Tests.FileSystems;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystem))]
public class FileSystemEventsTests() : UnitTestBase(MemoryFileSystem.CreateMemory())
{
    [Fact]
    public void WriteFile_NewFile_RaisesCreatingThenCreated()
    {
        // The parent must exist before subscribing, otherwise its own auto-creation adds extra events for the parent itself.
        var directory = GetExistedDirectory();
        var file = directory.GetFile("new.txt");
        var events = new List<string>();
        DefaultFileSystem.Creating += (_, e) => events.Add($"Creating:{e.Link.FullName}");
        DefaultFileSystem.Created += (_, e) => events.Add($"Created:{e.Link.FullName}");
        DefaultFileSystem.Changing += (_, _) => events.Add("Changing");
        DefaultFileSystem.Changed += (_, _) => events.Add("Changed");

        file.WriteAllText("content");

        Assert.Equal(new[] { $"Creating:{file.FullName}", $"Created:{file.FullName}" }, events);
    }

    [Fact]
    public void UpdateMetadata_ExistingFile_RaisesChangingThenChanged()
    {
        var file = GetExistedFile();
        var events = new List<string>();
        DefaultFileSystem.Changing += (_, e) => events.Add($"Changing:{e.Link.FullName}");
        DefaultFileSystem.Changed += (_, e) => events.Add($"Changed:{e.Link.FullName}");

        file.UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true });

        Assert.Equal(new[] { $"Changing:{file.FullName}", $"Changed:{file.FullName}" }, events);
    }

    [Fact]
    public async Task UpdateMetadataAsync_ExistingFile_RaisesChangingThenChangedAsync()
    {
        var file = GetExistedFile();
        var events = new List<string>();
        DefaultFileSystem.Changing += (_, e) => events.Add($"Changing:{e.Link.FullName}");
        DefaultFileSystem.Changed += (_, e) => events.Add($"Changed:{e.Link.FullName}");

        await file.UpdateMetadataAsync(new FileSystemLinkMetadata { IsHidden = true });

        Assert.Equal(new[] { $"Changing:{file.FullName}", $"Changed:{file.FullName}" }, events);
    }

    [Fact]
    public void UpdateMetadata_ParentWithoutWriteAccess_RaisesNothing()
    {
        var fileSystem = PermissionFileSystemOperations.CreateFileSystem(out var operations);
        fileSystem.GetFile("/parent/file.txt").WriteAllText("content");
        operations.WriteDenied.Add("/parent");

        var events = new List<string>();
        fileSystem.Changing += (_, _) => events.Add("Changing");
        fileSystem.Changed += (_, _) => events.Add("Changed");

        Assert.ThrowsAny<IOException>(() => fileSystem.GetFile("/parent/file.txt").UpdateMetadata(new FileSystemLinkMetadata { IsHidden = true }));

        Assert.Empty(events);
    }

    [Fact]
    public void WriteFile_ExistingFile_RaisesChangingThenChanged()
    {
        var file = GetExistedFile();
        var events = new List<string>();
        DefaultFileSystem.Creating += (_, _) => events.Add("Creating");
        DefaultFileSystem.Created += (_, _) => events.Add("Created");
        DefaultFileSystem.Changing += (_, e) => events.Add($"Changing:{e.Link.FullName}");
        DefaultFileSystem.Changed += (_, e) => events.Add($"Changed:{e.Link.FullName}");

        file.WriteAllText("new content");

        Assert.Equal(new[] { $"Changing:{file.FullName}", $"Changed:{file.FullName}" }, events);
    }

    [Fact]
    public void CreateDirectory_RaisesCreatingThenCreated()
    {
        // See WriteFile_NewFile_RaisesCreatingThenCreated for why the parent must pre-exist.
        var parent = GetExistedDirectory();
        var directory = parent.GetDirectory("Child");
        var events = new List<string>();
        DefaultFileSystem.Creating += (_, e) => events.Add($"Creating:{e.Link.FullName}");
        DefaultFileSystem.Created += (_, e) => events.Add($"Created:{e.Link.FullName}");

        directory.Create();

        Assert.Equal(new[] { $"Creating:{directory.FullName}", $"Created:{directory.FullName}" }, events);
    }

    [Fact]
    public void DeleteFile_RaisesDeletingThenDeleted()
    {
        var file = GetExistedFile();
        var events = new List<string>();
        DefaultFileSystem.Deleting += (_, e) => events.Add($"Deleting:{e.Link.FullName}");
        DefaultFileSystem.Deleted += (_, e) => events.Add($"Deleted:{e.Link.FullName}");

        file.Delete();

        Assert.Equal(new[] { $"Deleting:{file.FullName}", $"Deleted:{file.FullName}" }, events);
    }

    [Fact]
    public void DeleteDirectory_RaisesDeletingThenDeleted()
    {
        var directory = GetExistedDirectory();
        var events = new List<string>();
        DefaultFileSystem.Deleting += (_, e) => events.Add($"Deleting:{e.Link.FullName}");
        DefaultFileSystem.Deleted += (_, e) => events.Add($"Deleted:{e.Link.FullName}");

        directory.Delete();

        Assert.Equal(new[] { $"Deleting:{directory.FullName}", $"Deleted:{directory.FullName}" }, events);
    }

    [Fact]
    public void MoveFile_RaisesMovingThenMovedWithSourceAndDestination()
    {
        var file = GetExistedFile();
        var destination = GetDirectory(1);
        destination.Create();
        var destinationFile = destination.GetFile(file.Name);

        var events = new List<(string Phase, string Source, string Destination)>();
        DefaultFileSystem.Moving += (_, e) => events.Add(("Moving", e.Link.FullName, e.Destination.FullName));
        DefaultFileSystem.Moved += (_, e) => events.Add(("Moved", e.Link.FullName, e.Destination.FullName));

        file.Move(destinationFile);

        Assert.Equal(2, events.Count);
        Assert.Equal("Moving", events[0].Phase);
        Assert.Equal("Moved", events[1].Phase);
        Assert.Equal(file.FullName, events[0].Source);
        Assert.Equal(destinationFile.FullName, events[0].Destination);
    }

    [Fact]
    public void MoveDirectory_EmptyDirectory_RaisesMovingThenMovedOnce()
    {
        var directory = GetExistedDirectory();
        var destination = GetDirectory(1);

        var events = new List<string>();
        DefaultFileSystem.Moving += (_, _) => events.Add("Moving");
        DefaultFileSystem.Moved += (_, _) => events.Add("Moved");

        directory.Move(destination);

        string[] expected = ["Moving", "Moved"];
        Assert.Equal(expected, events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_ExistingFile_RaisesDeletedBeforeMovedAsync(bool async)
    {
        var source = DefaultFileSystem.GetFile("/reports/notes.txt");
        source.WriteAllText("notes");
        var destination = DefaultFileSystem.GetFile("/archive/notes.txt");
        destination.WriteAllText("old notes");
        var events = RecordEvents(DefaultFileSystem, "source");

        await TransferAsync(nameof(FileSystemExtensions.Move), async, source, destination);

        Assert.Equal(["source Moving /archive/notes.txt", "source Deleting /archive/notes.txt", "source Deleted /archive/notes.txt", "source Moved /archive/notes.txt"], events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_ExistingDirectory_RaisesDeletedBeforeMovingAsync(bool async)
    {
        DefaultFileSystem.GetFile("/reports/notes.txt").WriteAllText("notes");
        DefaultFileSystem.GetFile("/archive/notes.txt").WriteAllText("old notes");
        var events = RecordEvents(DefaultFileSystem, "source");

        await TransferAsync(nameof(FileSystemExtensions.Move), async, DefaultFileSystem.GetDirectory("/reports"), DefaultFileSystem.GetDirectory("/archive"));

        Assert.Equal(["source Deleting /archive", "source Deleted /archive", "source Moving /archive", "source Moved /archive"], events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_FileToOtherFileSystem_RaisesEventsInBothAsync(bool async)
    {
        var source = DefaultFileSystem.GetFile("/notes.txt");
        source.WriteAllText("notes");
        var destination = MemoryFileSystem.CreateMemory().GetFile("/notes.txt");
        var events = RecordEvents(DefaultFileSystem, "source");
        RecordEvents(destination.FileSystem, "destination", events);

        await TransferAsync(nameof(FileSystemExtensions.Move), async, source, destination);

        Assert.Equal(
            [
                "source Moving /notes.txt", "destination Moving /notes.txt",
                "destination Creating /notes.txt", "destination Created /notes.txt",
                "source Deleting /notes.txt", "source Deleted /notes.txt",
                "source Moved /notes.txt", "destination Moved /notes.txt"
            ],
            events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Move_DirectoryToOtherFileSystem_RaisesMovedInBothAsync(bool async)
    {
        DefaultFileSystem.GetFile("/reports/notes.txt").WriteAllText("notes");
        var destination = MemoryFileSystem.CreateMemory().GetDirectory("/archive");
        var events = RecordEvents(DefaultFileSystem, "source");
        RecordEvents(destination.FileSystem, "destination", events);

        await TransferAsync(nameof(FileSystemExtensions.Move), async, DefaultFileSystem.GetDirectory("/reports"), destination);

        Assert.Equal(
            [
                "source Moving /archive", "destination Moving /archive",
                "source Moving /archive/notes.txt", "destination Moving /archive/notes.txt",
                "source Moved /archive/notes.txt", "destination Moved /archive/notes.txt",
                "source Moved /archive", "destination Moved /archive"
            ],
            events.Where(x => x.Contains(" Mov")));
    }

    private static List<string> RecordEvents(FileSystem fileSystem, string name, List<string>? events = null)
    {
        events ??= [];
        fileSystem.Creating += (_, e) => events.Add($"{name} Creating {e.Link.FullName}");
        fileSystem.Created += (_, e) => events.Add($"{name} Created {e.Link.FullName}");
        fileSystem.Deleting += (_, e) => events.Add($"{name} Deleting {e.Link.FullName}");
        fileSystem.Deleted += (_, e) => events.Add($"{name} Deleted {e.Link.FullName}");
        fileSystem.Moving += (_, e) => events.Add($"{name} Moving {e.Destination.FullName}");
        fileSystem.Moved += (_, e) => events.Add($"{name} Moved {e.Destination.FullName}");

        return events;
    }
}
