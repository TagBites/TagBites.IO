using static TagBites.IO.Systems.VirtualFileSystemOperations;

namespace TagBites.IO.Virtual;

/// <summary>
/// Provides helpers for inspecting links obtained from a virtual file system (see <see cref="VirtualDirectory"/>),
/// specifically whether a link resolves to a real, mounted file system link underneath.
/// </summary>
public static class VirtualFileSystem
{
    /// <summary>
    /// Extract a source link if <see cref="FileSystemStructureLink"/> object is virtual link.
    /// </summary>
    /// <param name="link">The link to verification.</param>
    /// <returns>A <see cref="FileSystemStructureLink"/> object representing source link.</returns>
    public static FileSystemStructureLink? TryExtractSourceLink(FileSystemStructureLink link)
    {
        if (link.Info is RealLinkInfo realLinkInfo)
            return realLinkInfo.Link;

        return null;
    }

    /// <summary>
    /// Returns a information if the link is virtual.
    /// </summary>
    /// <param name="link">The link to verification.</param>
    /// <returns><see langword="true" /> if the link is virtual; otherwise, <see langword="false" />.</returns>
    public static bool IsVirtualLink(FileSystemStructureLink link)
    {
        return link.Info is RealLinkInfo;
    }
}
