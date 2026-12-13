namespace TagBites.IO;

internal static class IgnoredPathFilter
{
    internal static HashSet<string>? GetIgnoredNames(DirectoryLink directory, FileSystem otherFileSystem, List<string>? paths)
    {
        if (paths == null)
            return null;

        var names = new HashSet<string>(paths.Select(directory.FileSystem.CorrectPathInternal));
        var workingDirectory = names.Any(x => LinkIdentity.NeedsWorkingDirectory(directory, x))
            ? directory.FileSystem.ReadOperations.GetLinkInfo(PathUtils.CurrentSegment)
            : null;

        return GetIgnoredNames(directory, otherFileSystem, names, workingDirectory);
    }
    internal static async Task<HashSet<string>?> GetIgnoredNamesAsync(DirectoryLink directory, FileSystem otherFileSystem, List<string>? paths)
    {
        if (paths == null)
            return null;

        var names = new HashSet<string>(paths.Select(directory.FileSystem.CorrectPathInternal));
        var workingDirectory = names.Any(x => LinkIdentity.NeedsWorkingDirectory(directory, x))
            ? await directory.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(PathUtils.CurrentSegment).ConfigureAwait(false)
            : null;

        return GetIgnoredNames(directory, otherFileSystem, names, workingDirectory);
    }
    private static HashSet<string> GetIgnoredNames(DirectoryLink directory, FileSystem otherFileSystem, HashSet<string> names, IFileSystemStructureLinkInfo? workingDirectory)
    {
        var fileSystem = directory.FileSystem;
        var separator = fileSystem.DirectorySeparator;

        foreach (var name in names.Where(x => x.Length > 0).ToList())
        {
            if (otherFileSystem.HasRootedPaths)
            {
                var relativeName = name.TrimStart(separator);
                names.Add(relativeName);
                names.Add(separator + relativeName);
            }

            if (LinkIdentity.NeedsWorkingDirectory(directory, name)
                && LinkIdentity.ToAbsoluteLink(new DirectoryLink(fileSystem, name), workingDirectory).GetRelativeNameTo((DirectoryLink)LinkIdentity.ToAbsoluteLink(directory, workingDirectory)) is { Length: > 0 } nameInDirectory)
            {
                names.Add(fileSystem.GetPathPrefix(directory.FullName) + nameInDirectory);
            }
        }

        return new HashSet<string>(names.Select(fileSystem.GetComparableName), fileSystem.IgnoresLetterCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    }

    internal static bool IsIgnored(FileSystemStructureLink link, ICollection<string>? ignoredPaths)
    {
        if (ignoredPaths == null || ignoredPaths.Count == 0)
            return false;

        var name = link.FileSystem.GetComparableName(link.FullName);
        return ignoredPaths.Contains(name)
            || !link.FileSystem.IgnoresLetterCase && LinkIdentity.ToStorageLink(link).FileSystem.IgnoresLetterCase && ignoredPaths.Contains(name, StringComparer.OrdinalIgnoreCase);
    }
    internal static bool IsInsideIgnored(DirectoryLink directory, string relativeName, ICollection<string>? ignoredPaths)
    {
        for (var current = directory.GetDirectory(relativeName); current != null && current.FullName.Length > directory.FullName.Length; current = current.Parent)
            if (IsIgnored(current, ignoredPaths))
                return true;

        return false;
    }

    internal static bool HoldsIgnoredPath(FileSystemStructureLink link, ICollection<string>? ignoredPaths)
    {
        return IsIgnored(link, ignoredPaths)
            || link is DirectoryLink directory && ContainsIgnoredPath(directory, ignoredPaths) && directory.GetLinks().Any(x => HoldsIgnoredPath(x, ignoredPaths));
    }
    internal static async Task<bool> HoldsIgnoredPathAsync(FileSystemStructureLink link, ICollection<string>? ignoredPaths)
    {
        if (IsIgnored(link, ignoredPaths))
            return true;

        if (link is not DirectoryLink directory || !ContainsIgnoredPath(directory, ignoredPaths))
            return false;

        foreach (var child in await directory.GetLinksAsync().ConfigureAwait(false))
            if (await HoldsIgnoredPathAsync(child, ignoredPaths).ConfigureAwait(false))
                return true;

        return false;
    }

    internal static bool DeleteNotIgnored(FileSystemStructureLink link, ICollection<string>? ignoredPaths)
    {
        if (IsIgnored(link, ignoredPaths))
            return false;

        if (link is not DirectoryLink directory)
        {
            link.Delete();
            return true;
        }

        if (ContainsIgnoredPath(directory, ignoredPaths))
        {
            var isEmpty = true;
            foreach (var child in directory.GetLinks())
                isEmpty &= DeleteNotIgnored(child, ignoredPaths);

            if (!isEmpty)
                return false;
        }

        directory.Delete(true);
        return true;
    }
    internal static async Task<bool> DeleteNotIgnoredAsync(FileSystemStructureLink link, ICollection<string>? ignoredPaths)
    {
        if (IsIgnored(link, ignoredPaths))
            return false;

        if (link is not DirectoryLink directory)
        {
            await link.DeleteAsync().ConfigureAwait(false);
            return true;
        }

        if (ContainsIgnoredPath(directory, ignoredPaths))
        {
            var isEmpty = true;
            foreach (var child in await directory.GetLinksAsync().ConfigureAwait(false))
                isEmpty &= await DeleteNotIgnoredAsync(child, ignoredPaths).ConfigureAwait(false);

            if (!isEmpty)
                return false;
        }

        await directory.DeleteAsync(true).ConfigureAwait(false);
        return true;
    }
    private static bool ContainsIgnoredPath(DirectoryLink directory, ICollection<string>? ignoredPaths)
    {
        if (ignoredPaths == null || ignoredPaths.Count == 0)
            return false;

        var fileSystem = directory.FileSystem;
        var prefix = fileSystem.GetPathPrefix(fileSystem.GetComparableName(directory.FullName));
        var comparison = LinkIdentity.ToStorageLink(directory).FileSystem.IgnoresLetterCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return ignoredPaths.Any(x => x.StartsWith(prefix, comparison));
    }
}
