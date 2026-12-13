using System.Text;

namespace TagBites.Utils;

internal static class PathUtils
{
    internal const char DefaultSeparator = '/';
    internal const string DefaultSeparatorString = "/";
    internal const char WindowsSeparator = '\\';
    private const char ExtensionSeparator = '.';

    internal const string RootDirectory = DefaultSeparatorString;
    internal const string CurrentSegment = ".";
    internal const string ParentSegment = "..";

    private static readonly char[] s_separators = [DefaultSeparator, WindowsSeparator];

    internal static char[] InvalidPathCharacters { get; } = ['\0'];
    internal static char[] InvalidNameCharacters { get; } = ['\0', DefaultSeparator, WindowsSeparator];


    public static bool IsParentDirectory(string directory, string fullName, char separator, StringComparison comparison = StringComparison.Ordinal)
    {
        var end = directory.Length;
        if (directory[end - 1] == separator)
            --end;

        if (fullName.Length < end)
            return false;

        if (string.Compare(directory, 0, fullName, 0, end, comparison) != 0)
            return false;

        return fullName.Length == end
            || fullName[end] == separator;
    }

    public static string CorrectSeparators(string path, char separator, bool acceptNetworkPath = false)
    {
        var correctedPath = MergeSeparators(path, separator, acceptNetworkPath);
        var length = correctedPath.Length;

        if (length >= 2 && correctedPath[length - 1] == separator)
            correctedPath.Remove(length - 1, 1);

        return correctedPath.ToString();
    }
    public static StringBuilder MergeSeparators(string path, char separator, bool acceptNetworkPath)
    {
        var correctedPath = new StringBuilder(path.Length);

        for (var i = 0; i < path.Length; i++)
        {
            if (IsSeparator(path[i]))
            {
                // Skip consecutive slashes/backslashes.
                if (i <= (acceptNetworkPath ? 1 : 0) || correctedPath[correctedPath.Length - 1] != separator)
                    correctedPath.Append(separator);
            }
            else
                correctedPath.Append(path[i]);
        }

        return correctedPath;
    }

    public static bool HasRelativeSegment(string path)
    {
        var start = 0;

        for (var i = 0; i <= path.Length; i++)
        {
            if (i < path.Length && !IsSeparator(path[i]))
                continue;

            if (IsSegment(path, start, i - start, CurrentSegment) || IsSegment(path, start, i - start, ParentSegment))
                return true;

            start = i + 1;
        }

        return false;
    }
    private static bool IsSegment(string path, int start, int length, string segment) => length == segment.Length && string.CompareOrdinal(path, start, segment, 0, length) == 0;
    public static bool IsRelativeSegment(string name) => name is CurrentSegment or ParentSegment;
    public static string[] GetSegments(string path) => path.Split(s_separators);
    public static bool LeadsAbove(string relativePath, char separator)
    {
        if (!HasRelativeSegment(relativePath))
            return false;

        var depth = 0;

        foreach (var segment in relativePath.Split(separator))
        {
            if (segment == ParentSegment)
                --depth;
            else if (segment.Length > 0 && segment != CurrentSegment)
                ++depth;

            if (depth < 0)
                return true;
        }

        return false;
    }
    public static string ResolveRelativeSegments(string path, char separator)
    {
        var segments = new List<string>();

        foreach (var segment in path.Split(separator))
        {
            if (segment == ParentSegment)
            {
                if (segments.Count > 0)
                    segments.RemoveAt(segments.Count - 1);
            }
            else if (segment.Length > 0 && segment != CurrentSegment)
                segments.Add(segment);
        }

        return separator + string.Join(separator.ToString(), segments);
    }

    public static string Combine(string path1, string path2, char separator = DefaultSeparator)
    {
        if (string.IsNullOrEmpty(path2))
            return path1;

        if (string.IsNullOrEmpty(path1))
            return path2;

        var ch = path1[path1.Length - 1];

        if (!IsSeparator(ch))
            return path1 + separator + path2;

        return path1 + path2;
    }
    public static string GetFileName(string path)
    {
        var index = GetLastDirectorySeparator(path);
        return index == -1
            ? path
            : path.Substring(index + 1);
    }
    public static string? GetDirectoryName(string path)
    {
        var index = GetLastDirectorySeparator(path);
        if (index == -1)
            return null;

        return index == 0 && path.Length > 1
            ? path[0].ToString()
            : path.Substring(0, index);
    }
    public static string GetFileNameWithoutExtension(string path)
    {
        path = GetFileName(path);
        var index = path.LastIndexOf(ExtensionSeparator);
        return index == -1
            ? path
            : path.Substring(0, index);
    }
    public static string? GetExtension(string path)
    {
        path = GetFileName(path);
        var index = path.LastIndexOf(ExtensionSeparator);
        return index == -1
            ? null
            : path.Substring(index);
    }
    public static int GetLastDirectorySeparator(string path)
    {
        var length = path.Length;
        var index = length;

        while (--index >= 0)
        {
            var ch = path[index];
            if (IsSeparator(ch))
                return index;
        }

        return -1;
    }
    public static string TrimEndSeparators(string path) => path.TrimEnd(s_separators);
    private static bool IsSeparator(char ch) => ch is DefaultSeparator or WindowsSeparator;

    public static void ArgumentIsValidDirectoryName(string value, string name) => ArgumentIsValidDirectoryName(value, name, InvalidPathCharacters);
    public static void ArgumentIsValidDirectoryName(string value, string name, char[] invalidCharacters)
    {
        if (!IsValidDirectoryName(value, invalidCharacters))
            throw new ArgumentException("Directory name is invalid.", name);
    }
    public static void ArgumentIsValidFileName(string value, string name) => ArgumentIsValidFileName(value, name, InvalidNameCharacters);
    public static void ArgumentIsValidFileName(string value, string name, char[] invalidCharacters)
    {
        if (!IsValidFileName(value, invalidCharacters))
            throw new ArgumentException("File name is invalid.", name);
    }
    public static void ArgumentIsValidFullFileName(string value, string name) => ArgumentIsValidFullFileName(value, name, InvalidPathCharacters, InvalidNameCharacters);
    public static void ArgumentIsValidFullFileName(string value, string name, char[] invalidPathCharacters, char[] invalidNameCharacters)
    {
        if (!IsValidFullFileName(value, invalidPathCharacters, invalidNameCharacters))
            throw new ArgumentException("File path is invalid.", name);
    }
    public static void ArgumentEndsWithName(string value, string name)
    {
        if (!string.IsNullOrEmpty(value) && IsRelativeSegment(GetFileName(TrimEndSeparators(value))))
            throw new ArgumentException("File path is invalid.", name);
    }

    public static bool IsValidDirectoryName(string directoryName, char[] invalidCharacters)
    {
        if (string.IsNullOrWhiteSpace(directoryName))
            return false;

        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var i = 0; i < directoryName.Length; i++)
            if (invalidCharacters.Contains(directoryName[i]))
                return false;

        return true;
    }
    private static bool IsValidFileName(string fileName, char[] invalidCharacters)
    {
        if (string.IsNullOrWhiteSpace(fileName) || IsRelativeSegment(fileName))
            return false;

        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var i = 0; i < fileName.Length; i++)
            if (invalidCharacters.Contains(fileName[i]))
                return false;

        return true;
    }
    private static bool IsValidFullFileName(string fullFileName, char[] invalidPathCharacters, char[] invalidNameCharacters)
    {
        if (string.IsNullOrWhiteSpace(fullFileName))
            return false;

        var s = GetLastDirectorySeparator(fullFileName);
        var dirName = s == -1 ? null : fullFileName.Substring(0, s);
        var fileName = s == -1 ? fullFileName : fullFileName.Substring(s + 1, fullFileName.Length - s - 1);

        if (!string.IsNullOrWhiteSpace(dirName) && !IsValidDirectoryName(dirName!, invalidPathCharacters))
            return false;

        return IsValidFileName(fileName, invalidNameCharacters);
    }
}
