using TagBites.IO.Operations;
using TagBites.IO.Systems;

namespace TagBites.IO;

internal static class LinkIdentity
{
    internal static bool IsSameResource(FileSystemStructureLink source, FileSystemStructureLink destination) => GetIdentity(source, destination) != ResourceIdentity.Different;
    internal static async Task<bool> IsSameResourceAsync(FileSystemStructureLink source, FileSystemStructureLink destination) => await GetIdentityAsync(source, destination).ConfigureAwait(false) != ResourceIdentity.Different;
    internal static ResourceIdentity GetIdentity(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        if (source.Equals(destination))
            return ResourceIdentity.Same;

        source = ToStorageLink(source);
        destination = ToStorageLink(destination);

        if (source.FileSystem == destination.FileSystem && NeedsWorkingDirectory(source, destination.FullName))
        {
            var workingDirectory = source.FileSystem.ReadOperations.GetLinkInfo(PathUtils.CurrentSegment);
            var (absoluteSource, absoluteDestination) = (ToAbsoluteLink(source, workingDirectory), ToAbsoluteLink(destination, workingDirectory));

            if (CompareNames(absoluteSource, absoluteDestination) != ResourceIdentity.Different && (HasParentSegment(source) || HasParentSegment(destination))
                && HasOtherTarget(source.FileSystem.ReadOperations.GetLinkInfo(GetServerNameQuery(source)), source.FileSystem.ReadOperations.GetLinkInfo(GetServerNameQuery(destination))))
            {
                return ResourceIdentity.Different;
            }

            (source, destination) = (absoluteSource, absoluteDestination);
        }

        if (CompareNames(source, destination) is { } identity)
            return identity;

        if (!destination.Exists)
            return ResourceIdentity.Different;

        foreach (var (directory, sourceName, destinationName) in GetNamesChangingCase(source, destination))
        {
            var links = directory.FileSystem.ReadOperations.GetLinks(directory, new FileSystem.ListingOptions { SearchForFiles = true, SearchForDirectories = true });
            if (AreDifferentNames(directory.FileSystem, links, sourceName, destinationName))
                return ResourceIdentity.Different;
        }

        return ResourceIdentity.SameWithOtherCase;
    }
    internal static async Task<ResourceIdentity> GetIdentityAsync(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        if (source.Equals(destination))
            return ResourceIdentity.Same;

        source = ToStorageLink(source);
        destination = ToStorageLink(destination);

        if (source.FileSystem == destination.FileSystem && NeedsWorkingDirectory(source, destination.FullName))
        {
            var workingDirectory = await source.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(PathUtils.CurrentSegment).ConfigureAwait(false);
            var (absoluteSource, absoluteDestination) = (ToAbsoluteLink(source, workingDirectory), ToAbsoluteLink(destination, workingDirectory));

            if (CompareNames(absoluteSource, absoluteDestination) != ResourceIdentity.Different && (HasParentSegment(source) || HasParentSegment(destination))
                && HasOtherTarget(await source.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(GetServerNameQuery(source)).ConfigureAwait(false), await source.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(GetServerNameQuery(destination)).ConfigureAwait(false)))
            {
                return ResourceIdentity.Different;
            }

            (source, destination) = (absoluteSource, absoluteDestination);
        }

        if (CompareNames(source, destination) is { } identity)
            return identity;

        await destination.LoadInfoAsync().ConfigureAwait(false);
        if (!destination.Exists)
            return ResourceIdentity.Different;

        foreach (var (directory, sourceName, destinationName) in GetNamesChangingCase(source, destination))
        {
            await directory.LoadInfoAsync().ConfigureAwait(false);
            var links = await directory.FileSystem.ReadOperationsAsync.GetLinksAsync(directory, new FileSystem.ListingOptions { SearchForFiles = true, SearchForDirectories = true }).ConfigureAwait(false);
            if (AreDifferentNames(directory.FileSystem, links, sourceName, destinationName))
                return ResourceIdentity.Different;
        }

        return ResourceIdentity.SameWithOtherCase;
    }
    internal static ResourceIdentity? CompareNames(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        if (source.FileSystem != destination.FileSystem || !string.Equals(source.FullName, destination.FullName, StringComparison.OrdinalIgnoreCase))
            return ResourceIdentity.Different;

        if (source.FullName == destination.FullName)
            return ResourceIdentity.Same;

        return source.FileSystem.UsesDriveLetters ? ResourceIdentity.SameWithOtherCase : null;
    }
    private static IEnumerable<(DirectoryLink Directory, string SourceName, string DestinationName)> GetNamesChangingCase(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        while (true)
        {
            var parent = destination.Parent;

            if (source.Name != destination.Name)
                yield return (parent ?? destination.FileSystem.GetDirectory(PathUtils.CurrentSegment), source.Name, destination.Name);

            if (parent == null || source.Parent is not { } sourceParent)
                yield break;

            source = sourceParent;
            destination = parent;
        }
    }
    private static bool AreDifferentNames(FileSystem fileSystem, IList<IFileSystemStructureLinkInfo> links, string sourceName, string destinationName)
    {
        var names = links
            .Select(x => PathUtils.GetFileName(x.FullName.TrimEnd('/', '\\'), fileSystem.UsesDriveLetters))
            .Where(x => string.Equals(x, sourceName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return names.Count == 0 || names.Contains(sourceName) && names.Contains(destinationName);
    }

    internal static string? GetTargetName(IFileSystemStructureLinkInfo? directory, IFileSystemStructureLinkInfo? link, char separator)
    {
        return IsServerName(directory) && IsServerName(link) && PathUtils.IsParentDirectory(directory!.FullName, link!.FullName, separator)
            ? link.FullName.Substring(directory.FullName.Length).TrimStart(separator)
            : null;
    }
    private static bool HasOtherTarget(IFileSystemStructureLinkInfo? source, IFileSystemStructureLinkInfo? destination)
    {
        return (source == null || IsServerName(source)) && (destination == null || IsServerName(destination))
            && !string.Equals(source?.FullName, destination?.FullName, StringComparison.OrdinalIgnoreCase);
    }
    internal static bool HasServerNames(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        return source.FileSystem == destination.FileSystem && !source.FileSystem.HasRootedPaths && source.FileSystem.CustomPathOperation is not LocalFileSystemOperations;
    }
    private static bool IsServerName(IFileSystemStructureLinkInfo? info) => info != null && !PathUtils.HasRelativeSegment(info.FullName);
    internal static string GetServerNameQuery(FileSystemStructureLink link)
    {
        var index = link.FullName.LastIndexOf(link.FileSystem.DirectorySeparator) + 1;
        return link.FullName.Insert(index, PathUtils.CurrentSegment + link.FileSystem.DirectorySeparator);
    }

    internal static bool NeedsWorkingDirectory(FileSystemStructureLink link, string otherName)
    {
        if (link.FileSystem.HasRootedPaths || link.FileSystem.CustomPathOperation is LocalFileSystemOperations || otherName.Length == 0)
            return false;

        var separator = link.FileSystem.DirectorySeparator;
        return link.FullName[0] == separator != (otherName[0] == separator)
            || PathUtils.HasRelativeSegment(link.FullName)
            || PathUtils.HasRelativeSegment(otherName);
    }
    private static bool HasParentSegment(FileSystemStructureLink link) => link.FullName.Split('/', '\\').Contains("..");
    internal static FileSystemStructureLink ToAbsoluteLink(FileSystemStructureLink link, IFileSystemStructureLinkInfo? workingDirectory)
    {
        var separator = link.FileSystem.DirectorySeparator;
        var fullName = link.FullName[0] != separator && workingDirectory?.FullName[0] == separator
            ? PathUtils.Combine(workingDirectory.FullName, link.FullName, separator)
            : link.FullName;

        if (fullName[0] == separator)
            fullName = PathUtils.ResolveRelativeSegments(fullName, separator);

        return link is FileLink
            ? new FileLink(link.FileSystem, fullName)
            : new DirectoryLink(link.FileSystem, fullName);
    }
    internal static FileSystemStructureLink ToStorageLink(FileSystemStructureLink link)
    {
        while (IsVirtual(link.FileSystem) && VirtualFileSystemOperations.GetRealLink(link) is { } realLink)
            link = realLink;

        if (link.FileSystem.CustomPathOperation is not LocalFileSystemOperations)
            return link;

        var fileSystem = link.FileSystem.Operations is LocalFileSystemOperations || LocalFileSystemOperations.IsLocalInfo(link.Info)
            ? FileSystem.Local
            : link.FileSystem;
        var fullName = link.FileSystem.GetComparableName(link.FullName);

        return link is FileLink
            ? new FileLink(fileSystem, fullName)
            : new DirectoryLink(fileSystem, fullName);
    }
    internal static bool IsBelowIgnoringCase(FileSystemStructureLink link, DirectoryLink directory)
    {
        var storageDirectory = ToStorageLink(directory);
        if (storageDirectory.FileSystem.UsesDriveLetters || IsVirtual(storageDirectory.FileSystem))
            return true;

        return IsVirtual(directory.FileSystem)
            && PathUtils.IsParentDirectory(storageDirectory.FileSystem.GetPathPrefix(storageDirectory.FullName), ToStorageLink(link).FullName, storageDirectory.FileSystem.DirectorySeparator);
    }
    internal static bool IsVirtual(FileSystem fileSystem)
    {
        return fileSystem.SourceOperations is VirtualFileSystemOperations
            || fileSystem.SourceOperations is ProxyFileSystemOperations proxy && IsVirtual(proxy.System);
    }
}
