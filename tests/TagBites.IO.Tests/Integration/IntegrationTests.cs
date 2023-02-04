using Xunit;

namespace TagBites.IO.Tests
{
    public class IntegrationTests : UnitTestBase
    {
        [Fact]
        public void CopyFileBetweenSystem_CorrectResult()
        {
            var name = "test.txt";
            var file = GetDirectory().GetFile(name);
            var localText = "test";
            file.WriteAllText(localText);

            //var zipFile = Zip.GetFile(name);
            //zipFile.Write(file.Read());
            //var zipText = zipFile.ReadAllText();

            //Assert.Equal(localText, zipText);

        }
    }
}
