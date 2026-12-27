using TagBites.IO.Operations;
using TagBites.IO.Streams;

namespace TagBites.IO;

internal static class FileSystemTransfer
{
    private const char UniqueNameIndexSeparator = ' ';


    internal static FileSystemStructureLink TransferTo(IFileSystemLink source, DirectoryLink destination, FileSystem.TransferOptions options)
    {
        var name = GetTargetName(source);

        if (source is IFileResourceLink sf)
        {
            var newItem = destination.GetFile(name);
            return Transfer(sf, newItem, options) ?? newItem;
        }

        options.KeepsDestination = name == source.FileSystem.DirectorySeparatorString;
        return Transfer((DirectoryLink)source, destination.GetDirectory(name), options);
    }
    internal static async Task<FileSystemStructureLink> TransferToAsync(IFileSystemLink source, DirectoryLink destination, FileSystem.TransferOptions options)
    {
        var name = GetTargetName(source);

        if (source is IFileResourceLink sf)
        {
            var newItem = destination.GetFile(name);
            return await TransferAsync(sf, newItem, options).ConfigureAwait(false) ?? newItem;
        }

        options.KeepsDestination = name == source.FileSystem.DirectorySeparatorString;
        return await TransferAsync((DirectoryLink)source, destination.GetDirectory(name), options).ConfigureAwait(false);
    }
    private static string GetTargetName(IFileSystemLink source)
    {
        var name = PathUtils.IsRelativeSegment(source.Name) && source is DirectoryLink directory
            ? LinkIdentity.ToStorageLink(directory).Name
            : source.Name;

        if (PathUtils.IsRelativeSegment(name))
            throw new IOException($"The last segment of '{source.FullName}' is not a name.");

        return name;
    }

    internal static DirectoryLink Transfer(DirectoryLink source, DirectoryLink destination, FileSystem.TransferOptions options)
    {
        var mode = options.Mode;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (source.FileSystem.HasHierarchicalDirectories)
            source.RefreshInfo();

        var storageLink = LinkIdentity.ToStorageLink(source);
        if ((!source.Exists || storageLink.ExistsAsDifferentResource) && source.GetLinks().Count == 0)
            ThrowIfMissing(source, storageLink);
        if (IgnoredPathFilter.IsIgnored(source, options.IgnoredPaths))
            return destination;

        options.SourceLinks.AddRange(GetMountedLinks(source, options.IgnoredPaths));
        ThrowIfNested(source, destination, GetMountedLinks(destination, options.IgnoredDestinationPaths), options);

        if (IsVirtualDirectory(destination) || IsNested(destination, source))
            options.SourceLinks.Add(source);

        var hasSkipped = false;
        FileSystemStructureLink? currentLink = null;
        var remainingCount = 0;
        var toMove = new Stack<Tuple<FileSystemStructureLink, FileSystemStructureLink, bool>>();
        toMove.Push(Tuple.Create((FileSystemStructureLink)source, (FileSystemStructureLink)destination, false));

        while (toMove.Count > 0)
        {
            if (currentLink != null && toMove.Count == remainingCount)
            {
                options.SourceLinks.Remove(currentLink);
                currentLink = null;
            }

            var (item1, item2, moved) = toMove.Pop();
            if (!moved && options.SourceLinks.Contains(item1))
                (currentLink, remainingCount) = (item1, toMove.Count);

            if (IgnoredPathFilter.IsIgnored(item1, options.IgnoredPaths) || item2 != destination && IgnoredPathFilter.IsIgnored(item2, options.IgnoredDestinationPaths))
            {
                currentLink = null;
                continue;
            }

            if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && item2.ExistsAsDifferentResource)
            {
                if (item1 != source)
                    ThrowIfAmbiguous(item1, item1.Parent?.GetLinks());

                ThrowIfOverlapsSource(ToOtherType(item2), options);
            }

            // Files
            if (item1 is FileLink sf)
            {
                if (Transfer(sf, (FileLink)item2, options) == null)
                {
                    hasSkipped = true;
                    currentLink = null;
                }
                continue;
            }

            // Directories
            var sd = (DirectoryLink)item1;
            var dd = (DirectoryLink)item2;
            var overwrite = false;

            if (moved)
            {
                CompleteMove(sd, dd, hasSkipped, new FileSystemLinkMoveEventArgs(source, destination));
                continue;
            }

            if (mode != FileSystemLinkTransferMode.Sync && mode != FileSystemLinkTransferMode.FullSync && dd.FullNameExists)
            {
                var resolveMode = options.ResolveConflict(sd, dd);
                switch (resolveMode)
                {
                    case FileSystemConflictResolveMode.Skip:
                        hasSkipped = true;
                        currentLink = null;
                        continue;
                    case FileSystemConflictResolveMode.ChangeSourceName:
                        dd = GetDirectoryWithNextUniqueName(dd);
                        if (sd == source)
                            destination = dd;
                        break;
                    case FileSystemConflictResolveMode.Overwrite:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        overwrite = sd != source || !options.KeepsDestination;
                        break;
                    case FileSystemConflictResolveMode.MergeDirectories:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        break;
                    case FileSystemConflictResolveMode.Error:
                        throw new IOException($"Directory already exists ({dd.FullName}).");

                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && dd.ExistsAsDifferentResource)
            {
                DemandStorableName(dd);
                dd.FileSystem.GetFile(dd.FullName).Delete();
                dd.NeedRefresh();
            }

            var identity = LinkIdentity.GetIdentity(sd, dd);
            if (!NeedsTransfer(sd, dd, identity, mode))
                continue;

            DemandStorableName(dd);

            if (overwrite && identity == ResourceIdentity.Different)
            {
                if (IsNested(dd, sd) || IsTargetInside(dd, sd, true))
                    throw new IOException($"The source directory '{sd.FullName}' is inside the destination directory '{dd.FullName}'.");

                ThrowIfOverlapsSource(dd, options);
                ThrowIfMountMissing(sd, options.IgnoredPaths);

                if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem)
                {
                    if (!sd.Exists)
                        sd.RefreshInfo();

                    sd.DemandReadAccess();
                }

                if (IsSameDirectory(sd, dd))
                {
                    hasSkipped = true;
                    currentLink = null;
                    continue;
                }

                dd.Delete(true);
            }

            if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem && (!dd.Exists || identity != ResourceIdentity.Different))
            {
                sd.DemandReadAccess();
                dd.DemandWriteAccess();
                dd.Parent?.DemandWriteAccess();

                var e = new FileSystemLinkMoveEventArgs(sd, dd);
                sd.FileSystem.OnMoving(source.FileSystem, e);
                try
                {
                    sd.FileSystem.CheckWriteSupport();
                    var info = sd.FileSystem.WriteOperations!.MoveDirectory(sd, dd);
                    sd.Update(new FileSystem.NotFoundFileSystemLinkInfo(sd.FullName));
                    dd.Update(info);
                }
                catch
                {
                    sd.NeedRefresh();
                    dd.NeedRefresh();
                    throw;
                }
                sd.FileSystem.OnMoved(source.FileSystem, e);
                continue;
            }

            var children = sd.GetLinks();
            CheckLetterCase(children, dd, options);
            if (mode == FileSystemLinkTransferMode.FullSync && children.Count == 0)
                ThrowIfMountMissing(sd, options.IgnoredPaths);

            if (mode == FileSystemLinkTransferMode.Move)
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoving(source.FileSystem, e);

                if (children.Count == 0)
                {
                    CompleteMove(sd, dd, false, e);
                    continue;
                }

                toMove.Push(Tuple.Create((FileSystemStructureLink)sd, (FileSystemStructureLink)dd, true));
            }
            else
                dd.Create();

            foreach (var child in children)
                toMove.Push(Tuple.Create(child, GetChild(dd, child), false));

            if (mode == FileSystemLinkTransferMode.FullSync)
            {
                var existing = new HashSet<string>(children.Select(x => x.Name));
                foreach (var child in dd.GetLinks().Where(x => !existing.Contains(x.Name)))
                {
                    ThrowIfOverlapsSource(child, options);
                    IgnoredPathFilter.DeleteNotIgnored(child, options.IgnoredDestinationPaths);
                }
            }
        }

        return destination;
    }
    internal static async Task<DirectoryLink> TransferAsync(DirectoryLink source, DirectoryLink destination, FileSystem.TransferOptions options)
    {
        var mode = options.Mode;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (source.FileSystem.HasHierarchicalDirectories)
            await source.RefreshInfoAsync().ConfigureAwait(false);
        else
            await source.LoadInfoAsync().ConfigureAwait(false);
        await destination.LoadInfoAsync().ConfigureAwait(false);

        var storageLink = LinkIdentity.ToStorageLink(source);
        await storageLink.LoadInfoAsync().ConfigureAwait(false);
        if ((!source.Exists || storageLink.ExistsAsDifferentResource) && (await source.GetLinksAsync().ConfigureAwait(false)).Count == 0)
            ThrowIfMissing(source, storageLink);
        if (IgnoredPathFilter.IsIgnored(source, options.IgnoredPaths))
            return destination;

        options.SourceLinks.AddRange(await GetMountedLinksAsync(source, options.IgnoredPaths).ConfigureAwait(false));
        await ThrowIfNestedAsync(source, destination, await GetMountedLinksAsync(destination, options.IgnoredDestinationPaths).ConfigureAwait(false), options).ConfigureAwait(false);

        if (IsVirtualDirectory(destination) || await IsNestedAsync(destination, source).ConfigureAwait(false))
            options.SourceLinks.Add(source);

        var hasSkipped = false;
        FileSystemStructureLink? currentLink = null;
        var remainingCount = 0;
        var toMove = new Stack<Tuple<FileSystemStructureLink, FileSystemStructureLink, bool>>();
        toMove.Push(Tuple.Create((FileSystemStructureLink)source, (FileSystemStructureLink)destination, false));

        while (toMove.Count > 0)
        {
            if (currentLink != null && toMove.Count == remainingCount)
            {
                options.SourceLinks.Remove(currentLink);
                currentLink = null;
            }

            var (item1, item2, moved) = toMove.Pop();
            if (!moved && options.SourceLinks.Contains(item1))
                (currentLink, remainingCount) = (item1, toMove.Count);

            if (IgnoredPathFilter.IsIgnored(item1, options.IgnoredPaths) || item2 != destination && IgnoredPathFilter.IsIgnored(item2, options.IgnoredDestinationPaths))
            {
                currentLink = null;
                continue;
            }

            await item1.LoadInfoAsync().ConfigureAwait(false);
            await item2.LoadInfoAsync().ConfigureAwait(false);

            if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && item2.ExistsAsDifferentResource)
            {
                if (item1 != source)
                    ThrowIfAmbiguous(item1, item1.Parent is { } itemParent ? await itemParent.GetLinksAsync().ConfigureAwait(false) : null);

                await ThrowIfOverlapsSourceAsync(ToOtherType(item2), options).ConfigureAwait(false);
            }

            // Files
            if (item1 is FileLink sf)
            {
                if (await TransferAsync(sf, (FileLink)item2, options).ConfigureAwait(false) == null)
                {
                    hasSkipped = true;
                    currentLink = null;
                }
                continue;
            }

            // Directories
            var sd = (DirectoryLink)item1;
            var dd = (DirectoryLink)item2;
            var overwrite = false;

            if (moved)
            {
                await CompleteMoveAsync(sd, dd, hasSkipped, new FileSystemLinkMoveEventArgs(source, destination)).ConfigureAwait(false);
                continue;
            }

            if (mode != FileSystemLinkTransferMode.Sync && mode != FileSystemLinkTransferMode.FullSync && dd.FullNameExists)
            {
                var resolveMode = options.ResolveConflict(sd, dd);
                switch (resolveMode)
                {
                    case FileSystemConflictResolveMode.Skip:
                        hasSkipped = true;
                        currentLink = null;
                        continue;
                    case FileSystemConflictResolveMode.ChangeSourceName:
                        dd = GetDirectoryWithNextUniqueName(dd);
                        if (sd == source)
                            destination = dd;
                        break;
                    case FileSystemConflictResolveMode.Overwrite:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        overwrite = sd != source || !options.KeepsDestination;
                        break;
                    case FileSystemConflictResolveMode.MergeDirectories:
                        if (dd.ExistsAsDifferentResource)
                            throw new IOException("File with the same name already exists.");
                        break;
                    case FileSystemConflictResolveMode.Error:
                        throw new IOException($"Directory already exists ({dd.FullName}).");

                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            else if (mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync && dd.ExistsAsDifferentResource)
            {
                DemandStorableName(dd);
                var file = await dd.FileSystem.GetFileAsync(dd.FullName).ConfigureAwait(false);
                await file.DeleteAsync().ConfigureAwait(false);
                await dd.RefreshInfoAsync().ConfigureAwait(false);
            }

            var identity = await LinkIdentity.GetIdentityAsync(sd, dd).ConfigureAwait(false);
            if (!NeedsTransfer(sd, dd, identity, mode))
                continue;

            DemandStorableName(dd);

            if (overwrite && identity == ResourceIdentity.Different)
            {
                if (await IsNestedAsync(dd, sd).ConfigureAwait(false) || await IsTargetInsideAsync(dd, sd, true).ConfigureAwait(false))
                    throw new IOException($"The source directory '{sd.FullName}' is inside the destination directory '{dd.FullName}'.");

                await ThrowIfOverlapsSourceAsync(dd, options).ConfigureAwait(false);
                await ThrowIfMountMissingAsync(sd, options.IgnoredPaths).ConfigureAwait(false);

                if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem)
                {
                    if (!sd.Exists)
                        await sd.RefreshInfoAsync().ConfigureAwait(false);

                    sd.DemandReadAccess();
                }

                if (await IsSameDirectoryAsync(sd, dd).ConfigureAwait(false))
                {
                    hasSkipped = true;
                    currentLink = null;
                    continue;
                }

                await dd.DeleteAsync(true).ConfigureAwait(false);
            }

            if (mode == FileSystemLinkTransferMode.Move && sd.FileSystem == dd.FileSystem && (!dd.Exists || identity != ResourceIdentity.Different))
            {
                sd.DemandReadAccess();
                dd.DemandWriteAccess();

                if (dd.Parent is { } parent)
                {
                    await parent.LoadInfoAsync().ConfigureAwait(false);
                    parent.DemandWriteAccess();
                }

                var e = new FileSystemLinkMoveEventArgs(sd, dd);
                sd.FileSystem.OnMoving(source.FileSystem, e);
                try
                {
                    sd.FileSystem.CheckWriteSupport();
                    var info = await sd.FileSystem.WriteOperationsAsync!.MoveDirectoryAsync(sd, dd).ConfigureAwait(false);
                    sd.Update(new FileSystem.NotFoundFileSystemLinkInfo(sd.FullName));
                    dd.Update(info);
                }
                catch
                {
                    sd.NeedRefresh();
                    dd.NeedRefresh();
                    throw;
                }
                sd.FileSystem.OnMoved(source.FileSystem, e);
                continue;
            }

            var children = await sd.GetLinksAsync().ConfigureAwait(false);
            CheckLetterCase(children, dd, options);
            if (mode == FileSystemLinkTransferMode.FullSync && children.Count == 0)
                await ThrowIfMountMissingAsync(sd, options.IgnoredPaths).ConfigureAwait(false);

            if (mode == FileSystemLinkTransferMode.Move)
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoving(source.FileSystem, e);

                if (children.Count == 0)
                {
                    await CompleteMoveAsync(sd, dd, false, e).ConfigureAwait(false);
                    continue;
                }

                toMove.Push(Tuple.Create((FileSystemStructureLink)sd, (FileSystemStructureLink)dd, true));
            }
            else
                await dd.CreateAsync().ConfigureAwait(false);

            foreach (var child in children)
                toMove.Push(Tuple.Create(child, GetChild(dd, child), false));

            if (mode == FileSystemLinkTransferMode.FullSync)
            {
                var existing = new HashSet<string>(children.Select(x => x.Name));
                foreach (var child in (await dd.GetLinksAsync().ConfigureAwait(false)).Where(x => !existing.Contains(x.Name)))
                {
                    await ThrowIfOverlapsSourceAsync(child, options).ConfigureAwait(false);
                    await IgnoredPathFilter.DeleteNotIgnoredAsync(child, options.IgnoredDestinationPaths).ConfigureAwait(false);
                }
            }
        }

        return destination;
    }

    internal static FileLink? Transfer(IFileResourceLink source, FileLink destination, FileSystem.TransferOptions options)
    {
        var mode = options.Mode;
        if (mode == FileSystemLinkTransferMode.FullSync)
            mode = FileSystemLinkTransferMode.Sync;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (mode != FileSystemLinkTransferMode.Sync && destination.FullNameExists)
        {
            var resolveMode = options.ResolveConflict(source, destination);
            switch (resolveMode)
            {
                case FileSystemConflictResolveMode.Skip:
                    return null;
                case FileSystemConflictResolveMode.ChangeSourceName:
                    destination = GetFileWithNextUniqueName(destination);
                    break;
                case FileSystemConflictResolveMode.Overwrite:
                    if (destination.ExistsAsDifferentResource)
                        throw new IOException("Directory with the same name already exists.");
                    break;
                case FileSystemConflictResolveMode.MergeDirectories:
                case FileSystemConflictResolveMode.Error:
                    throw new IOException($"File already exists ({destination.FullName}).");
            }
        }
        else if (mode == FileSystemLinkTransferMode.Sync && destination.ExistsAsDifferentResource)
        {
            source.DemandReadAccess();
            if (source is FileLink { ExistsAsDifferentResource: true })
                throw new FileNotFoundException("File not found.", source.FullName);
            DemandStorableName(destination);

            var directory = destination.FileSystem.GetDirectory(destination.FullName);
            if (source is FileLink link && IsNested(directory, link))
                throw new IOException($"The source file '{source.FullName}' is inside the directory '{directory.FullName}' that it would replace.");

            if (IgnoredPathFilter.HoldsIgnoredPath(directory, options.IgnoredDestinationPaths))
                throw new IOException($"The directory '{directory.FullName}' holds an ignored path, so a file cannot replace it.");

            directory.Delete(true);
            destination.NeedRefresh();
        }

        var identity = source is FileLink file ? LinkIdentity.GetIdentity(file, destination) : ResourceIdentity.Different;
        if (!NeedsTransfer(source, destination, identity, mode))
        {
            source.DemandReadAccess();
            return destination;
        }

        if (identity == ResourceIdentity.Different && destination.Exists)
            ThrowIfOverlapsSource(destination, options);

        if (mode == FileSystemLinkTransferMode.Move)
        {
            if (source.FileSystem == destination.FileSystem && source is FileLink sf)
            {
                source.DemandReadAccess();
                destination.DemandWriteAccess();
                destination.Parent?.DemandWriteAccess();

                if (IsSameFile(sf, destination))
                    return null;

                var e = new FileSystemLinkMoveEventArgs(sf, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);

                var replaced = destination.Exists && identity == ResourceIdentity.Different
                    ? new FileSystemLinkChangeEventArgs(destination, FileSystemLinkEventType.Delete)
                    : null;
                if (replaced != null)
                    source.FileSystem.OnDeleting(source.FileSystem, replaced);

                try
                {
                    var info = source.FileSystem.WriteOperations!.MoveFile(sf, destination, identity == ResourceIdentity.Different);
                    sf.Update(new FileSystem.NotFoundFileLinkInfo(source.FullName));
                    destination.Update(info);
                }
                catch
                {
                    sf.NeedRefresh();
                    destination.NeedRefresh();
                    throw;
                }

                if (replaced != null)
                    source.FileSystem.OnDeleted(source.FileSystem, replaced);
                source.FileSystem.OnMoved(source.FileSystem, e);
            }
            else
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoving(source.FileSystem, e);

                if (!TransferWrite(source, destination, options))
                    return null;

                source.Delete();

                source.FileSystem.OnMoved(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoved(source.FileSystem, e);
            }
        }
        else
        {
            var overwrite = mode == FileSystemLinkTransferMode.Copy
                            || source.Length != destination.Length
                            || !destination.Exists
                            || options.FileContentComparer(source, destination) != true;

            if (overwrite)
            {
                if (!TransferWrite(source, destination, options))
                    return null;

                if (mode == FileSystemLinkTransferMode.Sync && LinkIdentity.ToStorageLink(destination).FileSystem.SupportsLastWriteTimeAttributes)
                    destination.UpdateMetadata(new FileSystemLinkMetadata { LastWriteTime = source.ModifyTime });
            }
        }

        return destination;
    }
    internal static async Task<FileLink?> TransferAsync(IFileResourceLink source, FileLink destination, FileSystem.TransferOptions options)
    {
        await source.LoadInfoAsync().ConfigureAwait(false);
        await destination.LoadInfoAsync().ConfigureAwait(false);

        var mode = options.Mode;
        if (mode == FileSystemLinkTransferMode.FullSync)
            mode = FileSystemLinkTransferMode.Sync;

        if (mode == FileSystemLinkTransferMode.Move)
            source.FileSystem.CheckWriteSupport();
        destination.FileSystem.CheckWriteSupport();

        if (mode != FileSystemLinkTransferMode.Sync && destination.FullNameExists)
        {
            var resolveMode = options.ResolveConflict(source, destination);
            switch (resolveMode)
            {
                case FileSystemConflictResolveMode.Skip:
                    return null;
                case FileSystemConflictResolveMode.ChangeSourceName:
                    destination = GetFileWithNextUniqueName(destination);
                    break;
                case FileSystemConflictResolveMode.Overwrite:
                    if (destination.ExistsAsDifferentResource)
                        throw new IOException("Directory with the same name already exists.");
                    break;
                case FileSystemConflictResolveMode.MergeDirectories:
                case FileSystemConflictResolveMode.Error:
                    throw new IOException($"File already exists ({destination.FullName}).");
            }
        }
        else if (mode == FileSystemLinkTransferMode.Sync && destination.ExistsAsDifferentResource)
        {
            source.DemandReadAccess();
            if (source is FileLink { ExistsAsDifferentResource: true })
                throw new FileNotFoundException("File not found.", source.FullName);
            DemandStorableName(destination);

            var directory = await destination.FileSystem.GetDirectoryAsync(destination.FullName).ConfigureAwait(false);
            if (source is FileLink link && await IsNestedAsync(directory, link).ConfigureAwait(false))
                throw new IOException($"The source file '{source.FullName}' is inside the directory '{directory.FullName}' that it would replace.");

            if (await IgnoredPathFilter.HoldsIgnoredPathAsync(directory, options.IgnoredDestinationPaths).ConfigureAwait(false))
                throw new IOException($"The directory '{directory.FullName}' holds an ignored path, so a file cannot replace it.");

            await directory.DeleteAsync(true).ConfigureAwait(false);
            await destination.RefreshInfoAsync().ConfigureAwait(false);
        }

        var identity = source is FileLink file ? await LinkIdentity.GetIdentityAsync(file, destination).ConfigureAwait(false) : ResourceIdentity.Different;
        if (!NeedsTransfer(source, destination, identity, mode))
        {
            source.DemandReadAccess();
            return destination;
        }

        if (identity == ResourceIdentity.Different && destination.Exists)
            await ThrowIfOverlapsSourceAsync(destination, options).ConfigureAwait(false);

        if (mode == FileSystemLinkTransferMode.Move)
        {
            if (source.FileSystem == destination.FileSystem && source is FileLink sf)
            {
                source.DemandReadAccess();
                destination.DemandWriteAccess();

                if (destination.Parent is { } parent)
                {
                    await parent.LoadInfoAsync().ConfigureAwait(false);
                    parent.DemandWriteAccess();
                }

                if (await IsSameFileAsync(sf, destination).ConfigureAwait(false))
                    return null;

                var e = new FileSystemLinkMoveEventArgs(sf, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);

                var replaced = destination.Exists && identity == ResourceIdentity.Different
                    ? new FileSystemLinkChangeEventArgs(destination, FileSystemLinkEventType.Delete)
                    : null;
                if (replaced != null)
                    source.FileSystem.OnDeleting(source.FileSystem, replaced);

                try
                {
                    var info = await source.FileSystem.WriteOperationsAsync!.MoveFileAsync(sf, destination, identity == ResourceIdentity.Different).ConfigureAwait(false);
                    sf.Update(new FileSystem.NotFoundFileLinkInfo(source.FullName));
                    destination.Update(info);
                }
                catch
                {
                    sf.NeedRefresh();
                    destination.NeedRefresh();
                    throw;
                }

                if (replaced != null)
                    source.FileSystem.OnDeleted(source.FileSystem, replaced);
                source.FileSystem.OnMoved(source.FileSystem, e);
            }
            else
            {
                var e = new FileSystemLinkMoveEventArgs(source, destination);
                source.FileSystem.OnMoving(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoving(source.FileSystem, e);

                if (!await TransferWriteAsync(source, destination, options).ConfigureAwait(false))
                    return null;

                await source.DeleteAsync().ConfigureAwait(false);

                source.FileSystem.OnMoved(source.FileSystem, e);
                if (source.FileSystem != destination.FileSystem)
                    destination.FileSystem.OnMoved(source.FileSystem, e);
            }
        }
        else
        {
            var overwrite = mode == FileSystemLinkTransferMode.Copy
                            || source.Length != destination.Length
                            || !destination.Exists
                            || options.FileContentComparer(source, destination) != true;

            if (overwrite)
            {
                if (!await TransferWriteAsync(source, destination, options).ConfigureAwait(false))
                    return null;

                if (mode == FileSystemLinkTransferMode.Sync && LinkIdentity.ToStorageLink(destination).FileSystem.SupportsLastWriteTimeAttributes)
                    await destination.UpdateMetadataAsync(new FileSystemLinkMetadata { LastWriteTime = source.ModifyTime }).ConfigureAwait(false);
            }
        }

        return destination;
    }

    private static bool TransferWrite(IFileResourceLink source, FileLink destination, FileSystem.TransferOptions options)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (options.Mode == FileSystemLinkTransferMode.Move && source is FileLink file && IsSameFile(file, destination))
                    return false;

                using var stream = OpenTransferStream(source, destination);
                destination.Write(stream);
                return true;
            }
            catch (Exception ex)
            {
                switch (options.ExceptionResolver(source, destination, ex, attempt))
                {
                    case FileSystemExceptionResolveMode.Skip:
                        return false;
                    case FileSystemExceptionResolveMode.Retry:
                        continue;
                    default:
                        throw;
                }
            }
        }
    }
    private static async Task<bool> TransferWriteAsync(IFileResourceLink source, FileLink destination, FileSystem.TransferOptions options)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (options.Mode == FileSystemLinkTransferMode.Move && source is FileLink file && await IsSameFileAsync(file, destination).ConfigureAwait(false))
                    return false;

                using var stream = await OpenTransferStreamAsync(source, destination).ConfigureAwait(false);
                await destination.WriteAsync(stream).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                switch (options.ExceptionResolver(source, destination, ex, attempt))
                {
                    case FileSystemExceptionResolveMode.Skip:
                        return false;
                    case FileSystemExceptionResolveMode.Retry:
                        continue;
                    default:
                        throw;
                }
            }
        }
    }
    private static Stream OpenTransferStream(IFileResourceLink source, FileLink destination)
    {
        return IsWriteBlockedByRead(source, destination)
            ? DelayWriteStream.CreateUsingTempFile(x =>
            {
                using var stream = OpenSourceStream(source);
                stream.CopyTo(x);
            })
            : OpenSourceStream(source);
    }
    private static async Task<Stream> OpenTransferStreamAsync(IFileResourceLink source, FileLink destination)
    {
        return IsWriteBlockedByRead(source, destination)
            ? await DelayWriteStream.CreateUsingTempFileAsync(async x =>
            {
                using var stream = await OpenSourceStreamAsync(source).ConfigureAwait(false);
                await stream.CopyToAsync(x).ConfigureAwait(false);
            }).ConfigureAwait(false)
            : await OpenSourceStreamAsync(source).ConfigureAwait(false);
    }
    public static Stream OpenSourceStream(IFileResourceLink source)
    {
        var length = LengthCheckStream.GetSupportedValue(() => source.Length) ?? 0;
        return LengthCheckStream.Wrap(source.Read(), length);
    }
    public static async Task<Stream> OpenSourceStreamAsync(IFileResourceLink source)
    {
        await source.LoadInfoAsync().ConfigureAwait(false);

        var length = LengthCheckStream.GetSupportedValue(() => source.Length) ?? 0;
        return LengthCheckStream.Wrap(await source.ReadAsync().ConfigureAwait(false), length);
    }
    private static bool IsWriteBlockedByRead(IFileResourceLink source, FileLink destination)
    {
        var storage = GetStorage(destination);
        return !storage.SupportsConcurrentWriteOperations && storage == GetStorage(source);
    }
    private static FileSystem GetStorage(IFileResourceLink link)
    {
        var fileSystem = link is FileLink file ? LinkIdentity.ToStorageLink(file).FileSystem : link.FileSystem;
        while (fileSystem.SourceOperations is ProxyFileSystemOperations proxy)
            fileSystem = proxy.System;

        return fileSystem;
    }

    private static bool IsSameFile(FileLink source, FileLink destination)
    {
        var (sourceLink, destinationLink) = (LinkIdentity.ToStorageLink(source), LinkIdentity.ToStorageLink(destination));
        if (sourceLink.FileSystem == destinationLink.FileSystem || !destination.Exists || !string.Equals(sourceLink.Name, destinationLink.Name, StringComparison.OrdinalIgnoreCase))
            return false;

        sourceLink.RefreshInfo();
        destinationLink.RefreshInfo();

        return sourceLink.Exists
            && destinationLink.Exists
            && GetState(sourceLink) == GetState(destinationLink)
            && IsNewFileShared(sourceLink, destinationLink)
            && (sourceLink.Name == destinationLink.Name || LinkIdentity.IsSameResource(sourceLink, GetFileInDirectory(sourceLink, destinationLink.Name)));
    }
    private static async Task<bool> IsSameFileAsync(FileLink source, FileLink destination)
    {
        await destination.LoadInfoAsync().ConfigureAwait(false);

        var (sourceLink, destinationLink) = (LinkIdentity.ToStorageLink(source), LinkIdentity.ToStorageLink(destination));
        if (sourceLink.FileSystem == destinationLink.FileSystem || !destination.Exists || !string.Equals(sourceLink.Name, destinationLink.Name, StringComparison.OrdinalIgnoreCase))
            return false;

        await sourceLink.RefreshInfoAsync().ConfigureAwait(false);
        await destinationLink.RefreshInfoAsync().ConfigureAwait(false);

        return sourceLink.Exists
            && destinationLink.Exists
            && GetState(sourceLink) == GetState(destinationLink)
            && await IsNewFileSharedAsync(sourceLink, destinationLink).ConfigureAwait(false)
            && (sourceLink.Name == destinationLink.Name || await LinkIdentity.IsSameResourceAsync(sourceLink, GetFileInDirectory(sourceLink, destinationLink.Name)).ConfigureAwait(false));
    }
    private static bool IsSameDirectory(DirectoryLink source, DirectoryLink destination)
    {
        var (sourceLink, destinationLink) = ((DirectoryLink)LinkIdentity.ToStorageLink(source), (DirectoryLink)LinkIdentity.ToStorageLink(destination));
        return sourceLink.FileSystem != destinationLink.FileSystem
            && HasSameEntry(sourceLink.GetLinks(), destinationLink.GetLinks())
            && IsNewFileShared(sourceLink, destinationLink);
    }
    private static async Task<bool> IsSameDirectoryAsync(DirectoryLink source, DirectoryLink destination)
    {
        var (sourceLink, destinationLink) = ((DirectoryLink)LinkIdentity.ToStorageLink(source), (DirectoryLink)LinkIdentity.ToStorageLink(destination));
        return sourceLink.FileSystem != destinationLink.FileSystem
            && HasSameEntry(await sourceLink.GetLinksAsync().ConfigureAwait(false), await destinationLink.GetLinksAsync().ConfigureAwait(false))
            && await IsNewFileSharedAsync(sourceLink, destinationLink).ConfigureAwait(false);
    }
    private static bool HasSameEntry(IEnumerable<FileSystemStructureLink> links, IEnumerable<FileSystemStructureLink> otherLinks)
    {
        return links.Select(x => (x.Name, GetState(x))).Intersect(otherLinks.Select(x => (x.Name, GetState(x)))).Any();
    }
    private static (long? Length, DateTime? ModifyTime) GetState(FileSystemStructureLink link)
    {
        return (link is FileLink file ? LengthCheckStream.GetSupportedValue(() => file.Length) : null, link.ModifyTime);
    }

    // Two file systems can open one directory, and only a file that appears in both of them proves it.
    private static bool IsNewFileShared(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        destination.FileSystem.CheckWriteSupport();
        if (destination.FileSystem.HasHierarchicalDirectories)
            destination.Parent?.DemandWriteAccess();

        var file = GetFileInDirectory(destination, $"{Guid.NewGuid():N}");
        file.Update(new FileSystem.NotFoundFileLinkInfo(file.FullName));
        try
        {
            using var content = new MemoryStream([0]);
            file.Update(destination.FileSystem.WriteOperations!.WriteFile(file, content, true));
            return source.FileSystem.ReadOperations.GetLinkInfo(GetFileInDirectory(source, file.Name).FullName) is { Exists: true, IsDirectory: false };
        }
        finally
        {
            try { destination.FileSystem.WriteOperations!.DeleteFile(file); }
            catch { /* ignored */ }
        }
    }
    private static async Task<bool> IsNewFileSharedAsync(FileSystemStructureLink source, FileSystemStructureLink destination)
    {
        destination.FileSystem.CheckWriteSupport();
        if (destination.FileSystem.HasHierarchicalDirectories && destination.Parent is { } parent)
        {
            await parent.LoadInfoAsync().ConfigureAwait(false);
            parent.DemandWriteAccess();
        }

        var file = GetFileInDirectory(destination, $"{Guid.NewGuid():N}");
        file.Update(new FileSystem.NotFoundFileLinkInfo(file.FullName));
        try
        {
            using var content = new MemoryStream([0]);
            file.Update(await destination.FileSystem.WriteOperationsAsync!.WriteFileAsync(file, content, true).ConfigureAwait(false));
            return await source.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(GetFileInDirectory(source, file.Name).FullName).ConfigureAwait(false) is { Exists: true, IsDirectory: false };
        }
        finally
        {
            try { await destination.FileSystem.WriteOperationsAsync!.DeleteFileAsync(file).ConfigureAwait(false); }
            catch { /* ignored */ }
        }
    }
    private static FileLink GetFileInDirectory(FileSystemStructureLink link, string name) => (link as DirectoryLink ?? link.Parent)?.GetFile(name) ?? link.FileSystem.GetFile(name);

    private static void ThrowIfMissing(DirectoryLink source, FileSystemStructureLink storageLink)
    {
        if (storageLink.FileSystem.HasHierarchicalDirectories || storageLink.ExistsAsDifferentResource || source.ExistsAsDifferentResource)
            throw new DirectoryNotFoundException($"Directory not found ('{source.FullName}').");
    }
    private static void ThrowIfMountMissing(DirectoryLink source, ICollection<string>? ignoredPaths)
    {
        foreach (var link in GetMountedLinks(source, ignoredPaths).OfType<DirectoryLink>().Append(source))
            if (GetMountedDirectory(link) is { } directory && (!directory.Exists || directory.ExistsAsDifferentResource))
                ThrowIfMissing(directory, directory);
    }
    private static async Task ThrowIfMountMissingAsync(DirectoryLink source, ICollection<string>? ignoredPaths)
    {
        foreach (var link in (await GetMountedLinksAsync(source, ignoredPaths).ConfigureAwait(false)).OfType<DirectoryLink>().Append(source))
        {
            if (GetMountedDirectory(link) is not { } directory)
                continue;

            await directory.LoadInfoAsync().ConfigureAwait(false);
            if (!directory.Exists || directory.ExistsAsDifferentResource)
                ThrowIfMissing(directory, directory);
        }
    }
    private static DirectoryLink? GetMountedDirectory(DirectoryLink directory)
    {
        return LinkIdentity.ToStorageLink(directory) is var link && link.FileSystem != directory.FileSystem && !LinkIdentity.IsVirtual(link.FileSystem)
            ? new DirectoryLink(link.FileSystem, link.FullName)
            : null;
    }

    private static List<FileSystemStructureLink> GetMountedLinks(DirectoryLink source, ICollection<string>? ignoredPaths)
    {
        var links = new List<FileSystemStructureLink>();
        if (!IsVirtualDirectory(source))
            return links;

        foreach (var link in source.GetLinks().Where(x => !IgnoredPathFilter.IsIgnored(x, ignoredPaths)))
        {
            if (link is DirectoryLink directory && IsVirtualDirectory(directory))
                links.AddRange(GetMountedLinks(directory, ignoredPaths));
            else
                links.Add(link);
        }

        return links;
    }
    private static async Task<List<FileSystemStructureLink>> GetMountedLinksAsync(DirectoryLink source, ICollection<string>? ignoredPaths)
    {
        var links = new List<FileSystemStructureLink>();
        if (!IsVirtualDirectory(source))
            return links;

        foreach (var link in (await source.GetLinksAsync().ConfigureAwait(false)).Where(x => !IgnoredPathFilter.IsIgnored(x, ignoredPaths)))
        {
            if (link is DirectoryLink directory && IsVirtualDirectory(directory))
                links.AddRange(await GetMountedLinksAsync(directory, ignoredPaths).ConfigureAwait(false));
            else
                links.Add(link);
        }

        return links;
    }
    private static bool IsVirtualDirectory(DirectoryLink directory)
    {
        return LinkIdentity.IsVirtual(directory.FileSystem) && LinkIdentity.ToStorageLink(directory) is var link && LinkIdentity.IsVirtual(link.FileSystem) && link.Exists;
    }

    private static void ThrowIfNested(DirectoryLink source, DirectoryLink destination, List<FileSystemStructureLink> destinationLinks, FileSystem.TransferOptions options)
    {
        foreach (var (sourcePart, destinationPart) in GetMountedPairs(source, destination, destinationLinks, options))
        {
            if (IsNested(sourcePart, destinationPart, options.IgnoredPaths))
                throw new IOException($"The destination directory '{destinationPart.FullName}' is inside the source directory '{sourcePart.FullName}'.");
            if (options.Mode == FileSystemLinkTransferMode.FullSync && IsNested(destinationPart, sourcePart, options.IgnoredDestinationPaths))
                throw new IOException($"The source directory '{sourcePart.FullName}' is inside the destination directory '{destinationPart.FullName}'.");
        }

        if (options.Mode == FileSystemLinkTransferMode.FullSync && IsTargetInside(destination, source, false, options.IgnoredDestinationPaths))
            throw new IOException($"The source directory '{source.FullName}' is inside the destination directory '{destination.FullName}'.");
    }
    private static async Task ThrowIfNestedAsync(DirectoryLink source, DirectoryLink destination, List<FileSystemStructureLink> destinationLinks, FileSystem.TransferOptions options)
    {
        foreach (var (sourcePart, destinationPart) in GetMountedPairs(source, destination, destinationLinks, options))
        {
            if (await IsNestedAsync(sourcePart, destinationPart, options.IgnoredPaths).ConfigureAwait(false))
                throw new IOException($"The destination directory '{destinationPart.FullName}' is inside the source directory '{sourcePart.FullName}'.");
            if (options.Mode == FileSystemLinkTransferMode.FullSync && await IsNestedAsync(destinationPart, sourcePart, options.IgnoredDestinationPaths).ConfigureAwait(false))
                throw new IOException($"The source directory '{sourcePart.FullName}' is inside the destination directory '{destinationPart.FullName}'.");
        }

        if (options.Mode == FileSystemLinkTransferMode.FullSync && await IsTargetInsideAsync(destination, source, false, options.IgnoredDestinationPaths).ConfigureAwait(false))
            throw new IOException($"The source directory '{source.FullName}' is inside the destination directory '{destination.FullName}'.");
    }
    private static IEnumerable<(DirectoryLink Source, DirectoryLink Destination)> GetMountedPairs(DirectoryLink source, DirectoryLink destination, List<FileSystemStructureLink> destinationLinks, FileSystem.TransferOptions options)
    {
        yield return (source, destination);

        foreach (var directory in options.SourceLinks.OfType<DirectoryLink>())
            yield return (directory, destination.GetDirectory(directory.GetRelativeNameTo(source)!));
        foreach (var directory in destinationLinks.OfType<DirectoryLink>())
            yield return (source.GetDirectory(directory.GetRelativeNameTo(destination)!), directory);
    }
    private static bool IsNested(DirectoryLink directory, FileSystemStructureLink link, ICollection<string>? ignoredPaths = null)
    {
        if (GetNestedName(directory, link) is { } name)
            return !IgnoredPathFilter.IsInsideIgnored(directory, name, ignoredPaths);

        var (outer, inner) = (LinkIdentity.ToStorageLink(directory), LinkIdentity.ToStorageLink(link));
        if (LinkIdentity.NeedsWorkingDirectory(outer, inner.FullName) && outer.FileSystem == inner.FileSystem)
        {
            var workingDirectory = outer.FileSystem.ReadOperations.GetLinkInfo(PathUtils.CurrentSegment);
            (outer, inner) = (LinkIdentity.ToAbsoluteLink(outer, workingDirectory), LinkIdentity.ToAbsoluteLink(inner, workingDirectory));
        }

        foreach (var (parent, relativeName) in GetParentsWithName(inner, outer))
            if (LinkIdentity.GetIdentity(parent, outer) != ResourceIdentity.Different && LinkIdentity.GetIdentity(outer, parent) != ResourceIdentity.Different)
                return !IgnoredPathFilter.IsInsideIgnored(directory, relativeName, ignoredPaths);

        return false;
    }
    private static async Task<bool> IsNestedAsync(DirectoryLink directory, FileSystemStructureLink link, ICollection<string>? ignoredPaths = null)
    {
        if (GetNestedName(directory, link) is { } name)
            return !IgnoredPathFilter.IsInsideIgnored(directory, name, ignoredPaths);

        var (outer, inner) = (LinkIdentity.ToStorageLink(directory), LinkIdentity.ToStorageLink(link));
        if (LinkIdentity.NeedsWorkingDirectory(outer, inner.FullName) && outer.FileSystem == inner.FileSystem)
        {
            var workingDirectory = await outer.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(PathUtils.CurrentSegment).ConfigureAwait(false);
            (outer, inner) = (LinkIdentity.ToAbsoluteLink(outer, workingDirectory), LinkIdentity.ToAbsoluteLink(inner, workingDirectory));
        }

        foreach (var (parent, relativeName) in GetParentsWithName(inner, outer))
            if (await LinkIdentity.GetIdentityAsync(parent, outer).ConfigureAwait(false) != ResourceIdentity.Different && await LinkIdentity.GetIdentityAsync(outer, parent).ConfigureAwait(false) != ResourceIdentity.Different)
                return !IgnoredPathFilter.IsInsideIgnored(directory, relativeName, ignoredPaths);

        return false;
    }
    private static string? GetNestedName(DirectoryLink directory, FileSystemStructureLink link)
    {
        return directory.FileSystem == link.FileSystem && link.FileSystem.HasRootedPaths && link.GetRelativeNameTo(directory) is { Length: > 0 } name
            ? name
            : null;
    }
    private static IEnumerable<(DirectoryLink Parent, string RelativeName)> GetParentsWithName(FileSystemStructureLink link, FileSystemStructureLink directory)
    {
        var relativeName = link.Name;

        for (var parent = link.Parent; parent != null; parent = parent.Parent)
        {
            if (LinkIdentity.CompareNames(parent, directory) != ResourceIdentity.Different)
                yield return (parent, relativeName);

            relativeName = parent.Name + link.FileSystem.DirectorySeparator + relativeName;
        }
    }
    private static bool IsTargetInside(DirectoryLink directory, DirectoryLink link, bool orSame, ICollection<string>? ignoredPaths = null)
    {
        var (outer, inner) = (LinkIdentity.ToStorageLink(directory), LinkIdentity.ToStorageLink(link));
        return LinkIdentity.HasServerNames(outer, inner)
            && LinkIdentity.GetTargetName(outer.FileSystem.ReadOperations.GetLinkInfo(LinkIdentity.GetServerNameQuery(outer)), inner.FileSystem.ReadOperations.GetLinkInfo(LinkIdentity.GetServerNameQuery(inner)), outer.FileSystem.DirectorySeparator) is { } name
            && (name.Length == 0 ? orSame : !IgnoredPathFilter.IsInsideIgnored(directory, name, ignoredPaths));
    }
    private static async Task<bool> IsTargetInsideAsync(DirectoryLink directory, DirectoryLink link, bool orSame, ICollection<string>? ignoredPaths = null)
    {
        var (outer, inner) = (LinkIdentity.ToStorageLink(directory), LinkIdentity.ToStorageLink(link));
        return LinkIdentity.HasServerNames(outer, inner)
            && LinkIdentity.GetTargetName(await outer.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(LinkIdentity.GetServerNameQuery(outer)).ConfigureAwait(false), await inner.FileSystem.ReadOperationsAsync.GetLinkInfoAsync(LinkIdentity.GetServerNameQuery(inner)).ConfigureAwait(false), outer.FileSystem.DirectorySeparator) is { } name
            && (name.Length == 0 ? orSame : !IgnoredPathFilter.IsInsideIgnored(directory, name, ignoredPaths));
    }

    private static void ThrowIfOverlapsSource(FileSystemStructureLink link, FileSystem.TransferOptions options)
    {
        if (options.SourceLinks.Count == 0 || IgnoredPathFilter.IsIgnored(link, options.IgnoredDestinationPaths))
            return;

        if (link is DirectoryLink virtualDirectory && IsVirtualDirectory(virtualDirectory))
        {
            foreach (var child in virtualDirectory.GetLinks())
                ThrowIfOverlapsSource(child, options);

            return;
        }

        foreach (var sourceLink in options.SourceLinks)
            if (LinkIdentity.IsSameResource(sourceLink, link)
                || link is DirectoryLink directory && IsNested(directory, sourceLink, options.IgnoredDestinationPaths)
                || sourceLink is DirectoryLink sourceDirectory && IsNested(sourceDirectory, link, options.IgnoredPaths))
                throw new IOException($"'{link.FullName}' overlaps the source '{sourceLink.FullName}', so it cannot be replaced or removed.");
    }
    private static async Task ThrowIfOverlapsSourceAsync(FileSystemStructureLink link, FileSystem.TransferOptions options)
    {
        if (options.SourceLinks.Count == 0 || IgnoredPathFilter.IsIgnored(link, options.IgnoredDestinationPaths))
            return;

        if (link is DirectoryLink virtualDirectory && IsVirtualDirectory(virtualDirectory))
        {
            foreach (var child in await virtualDirectory.GetLinksAsync().ConfigureAwait(false))
                await ThrowIfOverlapsSourceAsync(child, options).ConfigureAwait(false);

            return;
        }

        foreach (var sourceLink in options.SourceLinks)
            if (await LinkIdentity.IsSameResourceAsync(sourceLink, link).ConfigureAwait(false)
                || link is DirectoryLink directory && await IsNestedAsync(directory, sourceLink, options.IgnoredDestinationPaths).ConfigureAwait(false)
                || sourceLink is DirectoryLink sourceDirectory && await IsNestedAsync(sourceDirectory, link, options.IgnoredPaths).ConfigureAwait(false))
                throw new IOException($"'{link.FullName}' overlaps the source '{sourceLink.FullName}', so it cannot be replaced or removed.");
    }
    private static FileSystemStructureLink ToOtherType(FileSystemStructureLink link)
    {
        return link is FileLink
            ? new DirectoryLink(link.FileSystem, link.FullName)
            : new FileLink(link.FileSystem, link.FullName);
    }

    private static bool NeedsTransfer(IFileSystemLink source, IFileSystemLink destination, ResourceIdentity identity, FileSystemLinkTransferMode mode)
    {
        return identity == ResourceIdentity.Different
            || identity == ResourceIdentity.SameWithOtherCase && mode == FileSystemLinkTransferMode.Move && source.FileSystem == destination.FileSystem;
    }
    private static void DemandStorableName(FileSystemStructureLink destination) => destination.FileSystem.HostPathOperations?.DemandStorableName(destination);
    private static void ThrowIfAmbiguous(FileSystemStructureLink source, IList<FileSystemStructureLink>? siblings)
    {
        if (siblings?.Any(x => x.Type != source.Type && x.Name == source.Name) == true)
            throw new IOException($"The source holds both a file and a directory named '{source.FullName}'.");
    }
    private static void CheckLetterCase(IList<FileSystemStructureLink> children, DirectoryLink destination, FileSystem.TransferOptions options)
    {
        if (!LinkIdentity.ToStorageLink(destination).FileSystem.IgnoresLetterCase)
            return;

        var isMerged = options.IsBelowSharedName(destination);
        var names = isMerged ? options.MergedNames : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var child in children)
        {
            if (IgnoredPathFilter.IsIgnored(child, options.IgnoredPaths) || options.IgnoredDestinationPaths?.Count > 0 && IgnoredPathFilter.IsIgnored(GetChild(destination, child), options.IgnoredDestinationPaths))
                continue;

            if (names.Add(isMerged ? GetChild(destination, child).FullName : child.Name))
                continue;

            if (options.Mode is FileSystemLinkTransferMode.Sync or FileSystemLinkTransferMode.FullSync)
                throw new IOException($"The source holds another entry named '{child.FullName}' in a different letter case.");

            options.SharedNames.Add(GetChild(destination, child).FullName);
        }
    }

    private static FileSystemStructureLink GetChild(DirectoryLink directory, FileSystemStructureLink child)
    {
        return child is FileLink
            ? directory.GetFile(child.Name)
            : directory.GetDirectory(child.Name);
    }
    private static void CompleteMove(DirectoryLink source, DirectoryLink destination, bool hasSkipped, FileSystemLinkMoveEventArgs e)
    {
        destination.Create();

        if (hasSkipped && source.GetLinks().Count > 0)
            return;

        if (!IsRoot(source))
            source.Delete();

        source.FileSystem.OnMoved(source.FileSystem, e);
        if (source.FileSystem != destination.FileSystem)
            destination.FileSystem.OnMoved(source.FileSystem, e);
    }
    private static async Task CompleteMoveAsync(DirectoryLink source, DirectoryLink destination, bool hasSkipped, FileSystemLinkMoveEventArgs e)
    {
        await destination.CreateAsync().ConfigureAwait(false);

        if (hasSkipped && (await source.GetLinksAsync().ConfigureAwait(false)).Count > 0)
            return;

        if (!IsRoot(source))
            await source.DeleteAsync().ConfigureAwait(false);

        source.FileSystem.OnMoved(source.FileSystem, e);
        if (source.FileSystem != destination.FileSystem)
            destination.FileSystem.OnMoved(source.FileSystem, e);
    }

    private static bool IsRoot(DirectoryLink directory) => directory.FullName == directory.FileSystem.DirectorySeparatorString;

    private static DirectoryLink GetDirectoryWithNextUniqueName(DirectoryLink file)
    {
        var newName = GetNextUniqueName(file);
        if (file.Parent == null)
            return file.FileSystem.GetDirectory(newName);

        return file.Parent.GetDirectory(newName);
    }
    private static FileLink GetFileWithNextUniqueName(FileLink file)
    {
        var newName = GetNextUniqueName(file);
        if (file.Parent == null)
            return file.FileSystem.GetFile(newName);

        return file.Parent.GetFile(newName);
    }
    private static string GetNextUniqueName(FileSystemStructureLink link)
    {
        var parent = link.Parent;
        var names = parent != null
            ? new HashSet<string>(parent.GetLinks().Select(x => x.Name), StringComparer.OrdinalIgnoreCase)
            : null;

        var f = link as FileLink;
        var prefix = f != null ? f.NameWithoutExtension : link.Name;
        var suffix = f != null ? f.Extension : "";
        var index = 2;
        string name;

        do
        {
            name = prefix + UniqueNameIndexSeparator + index++ + suffix;
        }
        while (names?.Contains(name) ?? link.FileSystem.GetFile(name).FullNameExists);

        return name;
    }
}
