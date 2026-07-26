using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(FileSystemLinkMoveEventArgs))]
public class FileSystemLinkMoveEventArgsTests
{
    [Fact]
    public void Constructor_NullSourceDestination_ExceptionThrown()
    {
        var link = FileSystem.Local.GetDirectory("Test");

        Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(link, null!));
        Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(null!, link));
        Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(null!, null!));
    }

    [Fact]
    public void Constructor_SourceDestination_Succeeds()
    {
        // Unlike FileSystemLinkChangeEventArgs, a move event has no variable "type" to parametrize - the base class always fixes EventType to Move (verified below), regardless of the caller.
        var link = FileSystem.Local.GetDirectory("Source");
        var destination = FileSystem.Local.GetDirectory("Destination");
        var eventArgs = new FileSystemLinkMoveEventArgs(link, destination);

        Assert.Equal(link, eventArgs.Link);
        Assert.Equal(destination, eventArgs.Destination);
        Assert.Equal(FileSystemLinkEventType.Move, eventArgs.EventType);
    }
}
