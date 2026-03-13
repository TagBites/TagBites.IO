using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Xunit;
using Path = System.IO.Path;

namespace TagBites.IO.Tests
{
    public class UnitTestBase : IDisposable
    {
        protected FileSystem Local => FileSystem.Local;

        protected FileSystem DefaultFileSystem => Local;
        protected string TestDirectory { get; }

        public UnitTestBase()
        {
            string failure = string.Empty;
            try
            {
                if (DefaultFileSystem == Local)
                {
                    TestDirectory = Path.Combine(Directory.GetCurrentDirectory(), "UnitTests", GetType().Name);
                    Directory.CreateDirectory(TestDirectory);
                }
                else
                    TestDirectory = "test_" + GetType().Name;
            }
            catch (Exception ex)
            {
                failure += ex.ToString() + Environment.NewLine;
                Thread.Sleep(10);
            }

            if (DefaultFileSystem == Local)
                Assert.True(Directory.Exists(TestDirectory), $"UnitTestBase failed to create {TestDirectory}. {failure}");
        }

        ~UnitTestBase()
        {
            Dispose(true);
        }


        protected DirectoryLink GetDirectory(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            var path = GetTestDirectoryName(index, memberName, lineNumber);
            return DefaultFileSystem.GetDirectory(path);
        }
        protected DirectoryLink GetExistedDirectory(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            var path = GetTestDirectoryName(index, memberName, lineNumber);
            var directory = DefaultFileSystem.GetDirectory(path);
            if (!directory.Exists)
                directory.Create();

            return directory;
        }

        protected FileLink GetFile(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            var path = GetTestDirectoryName(index, memberName, lineNumber);
            var file = GetName(index, memberName, lineNumber);
            return DefaultFileSystem.GetDirectory(path).GetFile(file);
        }
        protected FileLink GetExistedFile(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            var path = GetTestDirectoryName(index, memberName, lineNumber);
            var directory = DefaultFileSystem.GetDirectory(path);
            if (!directory.Exists)
                directory.Create();

            var fileName = GetName(index, memberName, lineNumber) + ".txt";
            var file = directory.GetFile(fileName);
            file.WriteAllText("test");

            return file;
        }


        #region Generation

        protected string GetTestDirectoryName(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            return Path.Combine(TestDirectory, GetName(index, memberName, lineNumber));
        }
        protected string GetName(int? index = null, [CallerMemberName] string memberName = null, [CallerLineNumber] int lineNumber = 0)
        {
            var testFileName = GenerateName(index, memberName, lineNumber);
            var testFilePath = Path.Combine(TestDirectory, testFileName);

            const int maxLength = 260 - 5;

            var excessLength = testFilePath.Length - maxLength;

            if (excessLength > 0)
            {
                if (excessLength < memberName.Length + "...".Length)
                {
                    memberName = memberName.Substring(0, memberName.Length / 2 - excessLength / 2) + "..." + memberName.Substring(memberName.Length / 2 + excessLength / 2);

                    testFileName = GenerateName(index, memberName, lineNumber);
                    testFilePath = Path.Combine(TestDirectory, testFileName);
                }
                else
                {
                    return Guid.NewGuid().ToString("N").Substring(0, 10);
                }
            }

            Debug.Assert(testFilePath.Length <= maxLength + "...".Length);

            return testFileName;
        }
        private string GenerateName(int? index, string memberName, int lineNumber) =>
            string.Format(
                index.HasValue ? "{0}_{1}_{2}_{3}" : "{0}_{1}_{3}",
                memberName ?? "TestBase",
                lineNumber,
                index.GetValueOrDefault(),
                Guid.NewGuid().ToString("N").Substring(0, 8));

        #endregion

        #region IDisposable

        protected virtual void Dispose(bool disposing)
        {
            try
            {
                DefaultFileSystem.Dispose();

                if (DefaultFileSystem == Local)
                    Directory.Delete(TestDirectory, recursive: true);
            }
            catch { }
        }
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
