using Xunit;

namespace TagBites.IO.Tests.Core;

[Trait("Category", nameof(UnitTestBase))]
public class UnitTestBaseTests : UnitTestBase
{
    [Fact]
    public void GetExistedFile_MethodNameLongEnoughToOverflowTheWindowsPathLimit_ReturnsPathWithinTheLimit()
    {
        // The generated name appears twice in the path, and a path over 260 characters breaks the MSBuild globbing that runs over bin.
        var file = GetExistedFile();

        Assert.True(file.FullName.Length < 260, file.FullName);
    }
}
