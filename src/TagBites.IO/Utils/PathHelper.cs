using System.Text;

namespace TagBites.Utils;

internal static class PathHelper
{
    internal const char DefaultSeparator = '/';
    internal const string DefaultSeparatorString = "/";


    public static bool IsParentDirectory(string directory, string fullName, char separator)
    {
        var end = directory.Length;
        if (directory[end - 1] == separator)
            --end;

        if (fullName.Length < end)
            return false;

        for (var i = 0; i < end; i++)
            if (directory[i] != fullName[i])
                return false;

        return fullName.Length == end
            || fullName[end] == separator;
    }

    public static string CorrectSeparators(string path, char separator, bool acceptNetworkPath = false)
    {
        var correctedPath = new StringBuilder(path.Length);

        for (var i = 0; i < path.Length; i++)
        {
            if (path[i] is '/' or '\\')
            {
                // Skip consecutive slashes/backslashes.
                if (i <= (acceptNetworkPath ? 1 : 0) || correctedPath[correctedPath.Length - 1] != separator)
                    correctedPath.Append(separator);
            }
            else
                correctedPath.Append(path[i]);
        }

        if (correctedPath.Length >= 2 && correctedPath[correctedPath.Length - 1] == separator && correctedPath[correctedPath.Length - 2] != ':')
            correctedPath.Remove(correctedPath.Length - 1, 1);
        else if (correctedPath.Length >= 2 && correctedPath[correctedPath.Length - 1] == ':')
            correctedPath.Append(separator);

        return correctedPath.ToString();
    }

    public static string Combine(string path1, string path2, char separator = DefaultSeparator)
    {
        if (string.IsNullOrEmpty(path2))
            return path1;

        if (string.IsNullOrEmpty(path1))
            return path2;

        var ch = path1[path1.Length - 1];

        if (ch != Path.DirectorySeparatorChar && ch != Path.AltDirectorySeparatorChar && ch != Path.VolumeSeparatorChar)
            return path1 + separator + path2;

        return path1 + path2;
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
    public static string GetFileName(string path)
    {
        var index = GetLastDirectorySeparator(path);
        return index == -1
            ? path
            : path.Substring(index + 1);
    }
    public static string GetFileNameWithoutExtension(string path)
    {
        path = GetFileName(path);
        var index = path.LastIndexOf('.');
        return index == -1
            ? path
            : path.Substring(0, index);
    }
    public static string? GetExtension(string path)
    {
        path = GetFileName(path);
        var index = path.LastIndexOf('.');
        return index == -1
            ? null
            : path.Substring(index);
    }
    private static int GetLastDirectorySeparator(string path)
    {
        var length = path.Length;
        var index = length;

        while (--index >= 0)
        {
            var ch = path[index];
            if (ch == Path.DirectorySeparatorChar || ch == Path.AltDirectorySeparatorChar || ch == Path.VolumeSeparatorChar)
                return index;
        }

        return -1;
    }

    public static void ArgumentIsValidDirectoryName(string value, string name)
    {
        if (!IsValidDirectoryName(value))
            throw new ArgumentException("Directory name is invalid.", name);
    }
    public static void ArgumentIsValidFileName(string value, string name)
    {
        if (!IsValidFileName(value))
            throw new ArgumentException("File name is invalid.", name);
    }
    public static void ArgumentIsValidFullFileName(string value, string name)
    {
        if (!IsValidFullFileName(value))
            throw new ArgumentException("File path is invalid.", name);
    }

    private static bool IsValidDirectoryName(string directoryName)
    {
        if (string.IsNullOrWhiteSpace(directoryName))
            return false;

        var invalidCharacters = Path.GetInvalidPathChars();

        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var i = 0; i < directoryName.Length; i++)
            if (invalidCharacters.Contains(directoryName[i]))
                return false;

        return true;
    }
    private static bool IsValidFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var invalidCharacters = Path.GetInvalidFileNameChars();

        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var i = 0; i < fileName.Length; i++)
            if (invalidCharacters.Contains(fileName[i]))
                return false;

        return true;
    }
    private static bool IsValidFullFileName(string fullFileName)
    {
        if (string.IsNullOrWhiteSpace(fullFileName))
            return false;

        var s = Math.Max(fullFileName.LastIndexOf('\\'), fullFileName.LastIndexOf('/'));
        var dirName = s == -1 ? null : fullFileName.Substring(0, s);
        var fileName = s == -1 ? fullFileName : fullFileName.Substring(s + 1, fullFileName.Length - s - 1);

        if (!string.IsNullOrWhiteSpace(dirName) && !IsValidDirectoryName(dirName!))
            return false;

        return IsValidFileName(fileName);
    }
}
