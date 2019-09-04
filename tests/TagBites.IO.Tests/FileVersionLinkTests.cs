using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace TagBites.IO.Tests
{
    [Trait("Category", nameof(FileVersionLink))]
    public class FileVersionLinkTests : UnitTestBase
    {
        #region Type

        [Fact]
        public void Type_Valid_CorrectResult()
        {
            var file = GetFile();
           // file.

           // Assert.Equal(FileSystemLinkType.Directory, directory.Type);
        }

        #endregion

        // Info
        // Source
        // FullName
        // Name
        // Exists
        // CreationTime
        // ModifyTime

        // IsReadonly
        // CanRead
        // CanWrite
    }
}
