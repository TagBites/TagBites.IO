using System;
using Xunit;

namespace TagBites.IO.Tests.EventArgs
{
    [Trait("Category", nameof(FileSystemLinkChangeEventArgs))]
    public class FileSystemLinkChangeEventArgsTests
    {
        [Fact]
        public void Constructor_NullLink_ExceptionThrown()
        {
            Assert.Throws<ArgumentNullException>(() => new FileSystemLinkChangeEventArgs(null, FileSystemLinkEventType.Move));
        }

        [Theory]
        [InlineData(FileSystemLinkEventType.Create)]
        [InlineData(FileSystemLinkEventType.Change)]
        [InlineData(FileSystemLinkEventType.Move)]
        [InlineData(FileSystemLinkEventType.Delete)]
        public void Constructor_EvenType_Succeeds(FileSystemLinkEventType type)
        {
            var link = FileSystem.Local.GetDirectory("Test");
            var eventArgs = new FileSystemLinkChangeEventArgs(link, type);

            Assert.Equal(link, eventArgs.Link);
            Assert.Equal(type, eventArgs.EventType);
        }
    }
}
