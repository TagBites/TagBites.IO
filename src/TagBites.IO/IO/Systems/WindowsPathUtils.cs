namespace TagBites.IO.Systems;

internal static class WindowsPathUtils
{
    private const char VolumeSeparator = ':';
    private const string UncPrefix = @"\\";
    private const string DevicePrefix = @"\\.\";
    private const string VerbatimPrefix = @"\\?\";
    private const string VerbatimUncPrefix = VerbatimPrefix + @"UNC\";
    private const int UncRootSegmentCount = 4;

    private const char TrailingDot = '.';
    private const char TrailingSpace = ' ';

    private const string MiddleNameTrimProbeDirectoryName = "reports ";
    private const string MiddleNameTrimProbePath = @"C:\" + MiddleNameTrimProbeDirectoryName + @"\notes.txt";

    private static readonly bool s_trimsMiddleNames = !Path.GetFullPath(MiddleNameTrimProbePath).Contains(MiddleNameTrimProbeDirectoryName);


    public static string CorrectPath(string path, char separator)
    {
        var correctedPath = PathUtils.MergeSeparators(path, separator, true);
        var length = correctedPath.Length;

        if (length >= 2 && correctedPath[length - 1] == separator && correctedPath[length - 2] != VolumeSeparator)
            correctedPath.Remove(length - 1, 1);
        else if (length >= 2 && correctedPath[length - 1] == VolumeSeparator)
            correctedPath.Append(separator);

        return correctedPath.ToString();
    }
    public static string Combine(string path1, string path2, char separator)
    {
        return !string.IsNullOrEmpty(path1) && !string.IsNullOrEmpty(path2) && path1[path1.Length - 1] == VolumeSeparator
            ? path1 + path2
            : PathUtils.Combine(path1, path2, separator);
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

        if (path[index] == VolumeSeparator)
            return null;

        var newPath = index == 0 && path.Length > 1
            ? path[0].ToString()
            : path.Substring(0, index + (index == 2 && path[index - 1] == VolumeSeparator ? 1 : 0));

        if (newPath.Length == 0 || newPath == path)
            return null;

        if (newPath.StartsWith(UncPrefix, StringComparison.Ordinal) && newPath.IndexOf(PathUtils.WindowsSeparator, UncPrefix.Length) is var s && (s < 0 || s == newPath.Length - 1))
            return null;

        return newPath;
    }
    public static int GetLastDirectorySeparator(string path) => Math.Max(PathUtils.GetLastDirectorySeparator(path), path.LastIndexOf(VolumeSeparator));

    public static bool IsValidRelativePath(string fullName, string relativePath) => relativePath.IndexOf(VolumeSeparator) < 0 && (SkipsNormalization(fullName) || !HasTrimmedName(relativePath));
    public static void DemandStorableName(string fullName)
    {
        if (HasTrimmedName(fullName) || IsInMissingTrimmedDirectory(fullName))
            throw new IOException($"A name in '{fullName}' ends with a dot or a space, which Windows removes.");

        if (!fullName.StartsWith(DevicePrefix, StringComparison.Ordinal) && Path.GetFullPath(fullName).StartsWith(DevicePrefix, StringComparison.Ordinal))
            throw new IOException($"'{fullName}' is the name of a device.");
    }
    private static bool IsInMissingTrimmedDirectory(string fullName)
    {
        if (SkipsNormalization(fullName)
            || Path.GetDirectoryName(Path.GetFullPath(fullName)) is not { Length: > 0 } directory
            || !EndsWithTrimmedCharacter(directory))
        {
            return false;
        }

        if (directory.StartsWith(DevicePrefix, StringComparison.Ordinal))
            directory = directory.Substring(DevicePrefix.Length);

        return !Directory.Exists(directory.StartsWith(UncPrefix, StringComparison.Ordinal)
            ? VerbatimUncPrefix + directory.Substring(UncPrefix.Length)
            : VerbatimPrefix + directory);
    }
    private static bool HasTrimmedName(string fullName)
    {
        if (SkipsNormalization(fullName))
            return false;

        var hasDrive = fullName.Length > 1 && fullName[1] == VolumeSeparator;
        var names = PathUtils.GetSegments(hasDrive ? fullName.Substring(2) : fullName);
        var rootLength = IsUncPath(fullName) ? UncRootSegmentCount : 0;
        return names.Where((x, i) => i >= rootLength && IsTrimmedName(x, i == names.Length - 1)).Any();
    }
    private static bool IsTrimmedName(string name, bool isLast)
    {
        if (name.Length == 0 || PathUtils.IsRelativeSegment(name))
            return false;

        return isLast || s_trimsMiddleNames
            ? EndsWithTrimmedCharacter(name)
            : EndsWithSingleDot(name);
    }
    private static bool EndsWithTrimmedCharacter(string name) => name[name.Length - 1] is TrailingDot or TrailingSpace;
    private static bool EndsWithSingleDot(string name) => name[name.Length - 1] == TrailingDot && name[name.Length - 2] != TrailingDot;
    private static bool IsUncPath(string fullName) => fullName.StartsWith(UncPrefix, StringComparison.Ordinal) && !fullName.StartsWith(DevicePrefix, StringComparison.Ordinal);
    private static bool SkipsNormalization(string fullName) => fullName.StartsWith(VerbatimPrefix, StringComparison.Ordinal);
}
