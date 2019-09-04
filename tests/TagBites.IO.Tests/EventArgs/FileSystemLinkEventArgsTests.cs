using System;
using Xunit;

namespace TagBites.IO.Tests.EventArgs
{
    [Trait("Category", nameof(FileSystemLinkEventArgs))]
    public class FileSystemLinkEventArgsTests
    {
        [Fact]
        public void Constructor_NullLink_ExceptionThrown()
        {
            Assert.Throws<ArgumentNullException>(() => new FileSystemLinkEventArgs(null));
        }

        [Fact]
        public void Constructor_Link_Succeeds()
        {
            var link = FileSystem.Local.GetDirectory("Test");
            var eventArgs = new FileSystemLinkEventArgs(link);

            Assert.Equal(link, eventArgs.Link);
        }
    }
}
