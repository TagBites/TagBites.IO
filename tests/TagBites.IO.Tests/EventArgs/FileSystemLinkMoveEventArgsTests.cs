using System;
using Xunit;

namespace TagBites.IO.Tests.EventArgs
{
    [Trait("Category", nameof(FileSystemLinkMoveEventArgs))]
    public class FileSystemLinkMoveEventArgsTests
    {
        [Fact]
        public void Constructor_NullSourceDestination_ExceptionThrown()
        {
            var link = FileSystem.Local.GetDirectory("Test");

            Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(link, null));
            Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(null, link));
            Assert.Throws<ArgumentNullException>(() => new FileSystemLinkMoveEventArgs(null, null));
        }

        [Theory]
        [InlineData(FileSystemLinkEventType.Create)]
        [InlineData(FileSystemLinkEventType.Change)]
        [InlineData(FileSystemLinkEventType.Move)]
        [InlineData(FileSystemLinkEventType.Delete)]
        public void Constructor_SourceDestination_Succeeds(FileSystemLinkEventType type)
        {
            var link = FileSystem.Local.GetDirectory("Source");
            var destination = FileSystem.Local.GetDirectory("Destination");
            var eventArgs = new FileSystemLinkMoveEventArgs(link, destination);

            Assert.Equal(link, eventArgs.Link);
            Assert.Equal(destination, eventArgs.Destination);
        }
    }
}
