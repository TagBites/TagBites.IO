using System.Diagnostics;
using TagBites.IO.Operations;

namespace TagBites.IO;

/// <summary>
/// Provides a synchronization mechanism for file systems.
/// </summary>
[PublicAPI]
public class FileSystemLinkSynchronizer : IDisposable
{
    private const int MaxAttempts = 10;

    private readonly object _rootLocker = new();
    private readonly object _syncLocker = new();
    private readonly List<Item> _items = [];
    private readonly List<LinkWatcher> _watchers = [];
    private bool _enabled;
    private bool _synchronized;
    private readonly List<Item> _failedItems = [];
    private readonly LinkedList<PendingSync> _pendingSync = [];
    private readonly List<PendingSync> _runningSync = [];
    private int _blockedThreadCount;

    /// <summary>
    /// Occurs when a synchronization attempt fails.
    /// </summary>
    /// <remarks>
    /// A failed pair is retried up to ten times before it is abandoned, and the event is raised for every attempt.
    /// Handlers run on the background synchronization thread, and an exception thrown by a handler is ignored so
    /// that it cannot stop the synchronizer.
    /// A synchronization that a handler starts with <see cref="ForceSyncAsync"/> counts its attempts from the beginning.
    /// A handler must not start or wait for a new synchronization after every failure, because each failed attempt raises the event again.
    /// </remarks>
    public event EventHandler<FileSystemLinkSyncFailedEventArgs>? SyncFailed;

    /// <summary>
    /// Gets or sets a value indicating whether the synchronizer is enabled.
    /// </summary>
    /// <returns><see langword="true" /> if the synchronizer is enabled; otherwise, <see langword="false" />.</returns>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            lock (_rootLocker)
            {
                if (_enabled == value)
                    return;

                if (value)
                    Start();
                else
                    Stop();

                _enabled = value;

                if (value && _items.Count > 0)
                    Pending(_items.Select(x => new PendingSync(x) { OnlyWhenEnabled = true }));
            }
        }
    }
    /// <summary>
    /// Gets a value indicating whether the files and directories are synchronized.
    /// </summary>
    /// <remarks>
    /// The value stays <see langword="false" /> after the last attempt of a pair fails,
    /// until the pair is synchronized or removed.
    /// </remarks>
    /// <returns><see langword="true" /> if the files and directories are synchronized; otherwise, <see langword="false" />. If no value is set, returns a null reference.</returns>
    public bool? Synchronized => Enabled ? _synchronized && _failedItems.Count == 0 : null;

    /// <summary>
    /// Finalizes the instance. Managed state is released only by an explicit call to <see cref="Dispose()"/>.
    /// </summary>
    ~FileSystemLinkSynchronizer()
    {
        Dispose(false);
    }


    /// <summary>
    /// Adds a pair of links to the synchronization list with the specified mode.
    /// </summary>
    /// <param name="source">The link to the source file or directory.</param>
    /// <param name="destination">The link to the destination directory.</param>
    /// <param name="mode">The file system synchronization mode.</param>
    public void Add(FileSystemStructureLink source, DirectoryLink destination, FileSystemSynchronizeMode mode)
    {
        Item? item;

        lock (_rootLocker)
        {
            item = _items.FirstOrDefault(x => x.Source == source && x.Destination == destination);
            if (item != null)
                throw new ArgumentException("This pair is already registered.", nameof(source));

            lock (_syncLocker)
            {
                var locker = _runningSync.FirstOrDefault(x => x.Item.Source == source && x.Item.Destination == destination)?.Item.Locker;
                item = new Item(source, destination, mode, locker ?? new object());
            }

            if (Enabled)
                StartPair(item);

            _items.Add(item);
        }

        if (Enabled)
        {
            var sync = new PendingSync(item) { OnlyWhenEnabled = true };
            Pending([sync]);
        }
    }
    /// <summary>
    /// Removes a pair of links from the synchronization list.
    /// </summary>
    /// <param name="source">The link to the source file or directory.</param>
    /// <param name="destination">The link to the destination directory.</param>
    /// <returns><see langword="true" /> if the pair was removed; otherwise, <see langword="false" />.</returns>
    public bool Remove(FileSystemStructureLink source, DirectoryLink destination)
    {
        lock (_rootLocker)
        {
            var index = _items.FindIndex(x => x.Source == source && x.Destination == destination);
            if (index == -1)
                return false;

            var item = _items[index];
            _items.RemoveAt(index);
            item.IsRemoved = true;

            lock (_syncLocker)
                ClearFailure(item);

            if (Enabled)
                StopPair(item);
        }

        return true;
    }

    private void Start()
    {
        List<Exception>? exceptions = null;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];

            try
            {
                StartPair(item);
            }
            catch (Exception ex)
            {
                exceptions = [ex];

                for (--i; i >= 0; i--)
                {
                    try
                    {
                        StopPair(_items[i]);
                    }
                    catch (Exception ex2)
                    {
                        exceptions.Add(ex2);
                    }
                }

                break;
            }
        }

        if (exceptions != null)
            throw new AggregateException(exceptions);
    }
    private void Stop(bool throwExceptions = true)
    {
        List<Exception>? exceptions = null;

        foreach (var item in _items)
            try
            {
                StopPair(item);
            }
            catch (Exception ex)
            {
                if (throwExceptions)
                {
                    exceptions ??= [];
                    exceptions.Add(ex);
                }
            }

        if (exceptions != null)
            throw new AggregateException(exceptions);
    }

    private void StartPair(Item item)
    {
        CreateWatcher(item.Source, item);

        if (item.Mode == FileSystemSynchronizeMode.BothWaysUsingLastWriteTime)
            CreateWatcher(item.Destination, item);
    }
    private void StopPair(Item item)
    {
        RemoveWatcher(item.Source, item);

        if (item.Mode == FileSystemSynchronizeMode.BothWaysUsingLastWriteTime)
            RemoveWatcher(item.Destination, item);
    }

    private LinkWatcher? GetWatcher(FileSystemStructureLink source, bool create = false)
    {
        var item = _watchers.FirstOrDefault(x => (FileSystemStructureLink)x.Watcher.Link == source);
        if (item == null && create)
        {
            IFileSystemLinkWatcher? watcher = null;
            try
            {
                watcher = source is DirectoryLink directory
                    ? directory.CreateWatcher(true)
                    : source.CreateWatcher();
                watcher.Changed += Watcher_Changed;
                watcher.Created += Watcher_Changed;
                watcher.Deleted += Watcher_Changed;
                watcher.Moved += Watcher_Changed;
            }
            catch
            {
                try { watcher?.Dispose(); }
                catch { /* Ignored */ }

                throw;
            }

            item = new LinkWatcher(watcher);
            _watchers.Add(item);
        }

        return item;
    }
    private void CreateWatcher(FileSystemStructureLink source, Item related)
    {
        var watcher = GetWatcher(source, true);
        watcher!.Related.Add(related);
    }
    private void RemoveWatcher(FileSystemStructureLink source, Item related)
    {
        var watcher = GetWatcher(source);
        if (watcher == null)
            return;

        watcher.Related.Remove(related);

        if (watcher.Related.Count == 0)
        {
            try
            {
                watcher.Watcher.Dispose();
            }
            catch
            {
                // Ignore
            }

            _watchers.Remove(watcher);
        }
    }

    private void Watcher_Changed(object? sender, FileSystemLinkChangeEventArgs e)
    {
        if (Enabled)
            Task.Run(() => QueueRelatedAsync(sender, e));
    }
    private async Task QueueRelatedAsync(object? sender, FileSystemLinkChangeEventArgs e)
    {
        var links = e is FileSystemLinkMoveEventArgs move ? new[] { e.Link, move.Destination } : [e.Link];
        List<Item> items;
        List<FileSystemStructureLink> destinations;
        Task<IFileSystemStructureLinkInfo?>? workingDirectoryTask;

        lock (_rootLocker)
        {
            if (!Enabled || _watchers.FirstOrDefault(x => x.Watcher == sender) is not { } watcher)
                return;

            items = watcher.Related.ToList();
            destinations = _items.Select(x => x.Destination).Where(x => x.FileSystem == watcher.Watcher.Link.FileSystem).ToList();

            // The result of the lookup cannot change these pairs, so they do not wait for it.
            var knownItems = items.Where(x => links.Any(y => IsKnownInSource(y, x.Source))).ToList();
            Queue(knownItems);
            items.RemoveAll(knownItems.Contains);

            workingDirectoryTask = links.Any(x => NeedsWorkingDirectory(x, items, destinations)) ? watcher.GetWorkingDirectoryAsync() : null;
        }

        IFileSystemStructureLinkInfo? workingDirectory = null;
        try
        {
            if (workingDirectoryTask != null)
                workingDirectory = await workingDirectoryTask.ConfigureAwait(false);
        }
        catch { /* The names are compared as they are. */ }

        Queue(items.Where(x => links.Any(y => !IsOnlyInDestination(y, x.Source, destinations, workingDirectory))));
    }
    private void Queue(IEnumerable<Item> items)
    {
        lock (_syncLocker)
        {
            var changedItems = items.ToList();
            var idleItems = changedItems.Where(x => !x.IsQueued).ToList();
            if (idleItems.Count > 0)
                _ = Pending(idleItems.Select(x => new PendingSync(x) { OnlyWhenEnabled = true }));
            else if (changedItems.Count > 0)
            {
                // The thread that would take the queued pair can be busy with another one.
                _ = Task.Run(SyncThread);
            }
        }
    }

    /// <summary>
    /// Waits for synchronization.
    /// </summary>
    /// <remarks>
    /// The method waits for the next automatic attempt of every failed pair, which follows a pause of one to five seconds.
    /// Call <see cref="ForceSyncAsync"/> to start the synchronization without the pause.
    /// An abandoned pair starts a new series of attempts at once, and the method waits for the first one.
    /// A handler of a file system event must not call this method,
    /// because the synchronization that raised the event cannot end before the handler returns.
    /// </remarks>
    public void WaitForSync() => WaitForSync(-1);
    /// <summary>
    /// Waits for the synchronization to finish, up to the specified timeout.
    /// </summary>
    /// <param name="timeout">The synchronization timeout.</param>
    public void WaitForSync(TimeSpan timeout)
    {
        var totalMilliseconds = (long)timeout.TotalMilliseconds;
        if (totalMilliseconds < -1L || totalMilliseconds > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(timeout));

        WaitForSync((int)totalMilliseconds);
    }
    /// <summary>
    /// Waits for the synchronization to finish, up to the specified timeout in milliseconds.
    /// </summary>
    /// <param name="timeoutInMilliseconds">The synchronization timeout in milliseconds.</param>
    public void WaitForSync(int timeoutInMilliseconds)
    {
        if (Synchronized == true)
            return;

        var stopwatch = Stopwatch.StartNew();
        var tasks = JoinSync(out var includesStartedSync);
        if (!Task.WaitAll(tasks, timeoutInMilliseconds) || !includesStartedSync)
            return;

        // A pass that had already started can miss a change reported before this call, the next pass includes it.
        var remainingTime = timeoutInMilliseconds < 0 ? timeoutInMilliseconds : Math.Max(0, timeoutInMilliseconds - (int)stopwatch.ElapsedMilliseconds);
        Task.WaitAll(GetActiveSyncTasks(), remainingTime);
    }
    private Task[] JoinSync(out bool includesStartedSync)
    {
        lock (_rootLocker)
        lock (_syncLocker)
        {
            var active = _pendingSync.Concat(_runningSync).Where(x => !x.HasFailed && (x.Item.IsRemoved || !IsCanceled(x) && (Enabled || !x.HasStarted))).ToList();
            var idle = _items.Where(x => !(Enabled && x.IsSynchronized) && active.All(y => y.Item != x)).ToList();
            var tasks = active.SelectMany(x => x.Completions).Select(x => (Task)x.Task).ToList();

            includesStartedSync = active.Any(x => x.HasStarted);

            if (idle.Count > 0)
                tasks.Add(Pending(idle.Select(x => new PendingSync(x) { OnlyWhenEnabled = Enabled, WaitsForRetry = true })));

            return [.. tasks];
        }
    }
    private Task[] GetActiveSyncTasks()
    {
        lock (_syncLocker)
            return [.. _pendingSync.Concat(_runningSync).Where(x => !x.HasFailed && !IsCanceled(x)).SelectMany(x => x.Completions).Select(x => x.Task)];
    }

    /// <summary>
    /// Asynchronously forces synchronization.
    /// </summary>
    /// <remarks>A handler of a file system event must not wait for the returned task, because the synchronization that raised the event cannot end before the handler returns.</remarks>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task ForceSyncAsync()
    {
        List<Item> items;

        lock (_rootLocker)
            items = _items.ToList();

        return items.Count == 0
            ? Task.CompletedTask
            : Pending(items.Select(x => new PendingSync(x)));
    }

    private Task Pending(IEnumerable<PendingSync> sync)
    {
        lock (_syncLocker)
        {
            _synchronized = false;
            var completions = new List<Task>();
            foreach (var item in sync)
            {
                item.Item.IsQueued = true;
                item.Item.IsSynchronized = false;
                completions.AddRange(item.Completions.Select(x => x.Task));

                // A queued pass that runs before new content reaches its source cannot replace this one.
                var waiting = _runningSync.Where(x => !x.HasStarted).Concat(_pendingSync).ToList();
                var index = waiting.FindLastIndex(x => x.Item == item.Item);
                if (index != -1 && (waiting.FindIndex(x => x.Item == item.Item) != index || !waiting.Skip(index + 1).Any(x => IsSourceOf(x.Item.Destination, item.Item))))
                    waiting[index].Merge(item);
                else
                    _pendingSync.AddLast(item);
            }

            _ = Task.Run(SyncThread);

            return Task.WhenAll(completions);
        }
    }
    private void SyncThread()
    {
        while (true)
        {
            // Find next task
            PendingSync item;

            lock (_syncLocker)
            {
                if (GetNextSync() is not { } next)
                {
                    _blockedThreadCount = Math.Min(_blockedThreadCount + 1, _pendingSync.Count);
                    return;
                }

                item = next;
                _pendingSync.Remove(item);
                _runningSync.Add(item);

                if (IsCanceled(item))
                {
                    item.Item.IsQueued = IsPending(item.Item);
                    CompleteSync(item);
                    continue;
                }
            }

            // Sync
            SyncPair(item);
            CompleteSync(item);
        }
    }
    private PendingSync? GetNextSync()
    {
        // Chained pairs run in the order of the queue, and a pair that waits for one of them does not stop the others.
        var earlier = _runningSync.Where(x => !x.HasFailed).Select(x => x.Item).ToList();

        foreach (var item in _pendingSync)
        {
            if (IsCanceled(item) || !earlier.Any(x => x == item.Item || IsSourceOf(x.Destination, item.Item) || IsSourceOf(item.Item.Destination, x)))
                return item;

            earlier.Add(item.Item);
        }

        return null;
    }
    private bool IsPending(Item pair) => _pendingSync.Any(x => x.Item == pair);
    private void SyncPair(PendingSync item)
    {
        var pair = item.Item;
        var source = pair.Source;
        var destination = pair.Destination;
        Exception exception;
        PendingSync? retry;

        lock (pair.Locker)
        {
            lock (_syncLocker)
            {
                pair.IsQueued = IsPending(pair);
                item.HasStarted = true;
                if (IsCanceled(item) || JoinRetry(item))
                {
                    ReleaseSync(item);
                    return;
                }
            }

            try
            {
                if (pair.Mode == FileSystemSynchronizeMode.OneWay || pair.Mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting)
                {
                    source.RefreshInfo();
                    source.SyncWith(destination, pair.Mode);
                }

                lock (_syncLocker)
                {
                    pair.IsSynchronized = !pair.IsQueued;
                    ClearFailure(pair);
                    ReleaseSync(item);
                }

                return;
            }
            catch (Exception ex)
            {
                exception = ex;

                // The next pass of the pair starts when the lock ends, and it has to find the retry.
                lock (_syncLocker)
                {
                    retry = CreateRetry(item);

                    // The handler can take long or wait for a pair that waits for this one.
                    ResumeBlockedThreads();
                    if (_pendingSync.Count > 0)
                        _ = Task.Run(SyncThread);
                }
            }
        }

        if (SyncFailed is { } handler)
        {
            try { handler(this, new FileSystemLinkSyncFailedEventArgs(source, destination, exception, item.Attempt, retry != null)); }
            catch { /* ignored */ }
        }

        if (retry != null)
            StartRetry(retry);
    }
    private void CompleteSync(PendingSync item)
    {
        ReleaseSync(item);

        foreach (var completion in item.Completions)
            completion.SetResult(true);
    }
    private void ReleaseSync(PendingSync item)
    {
        lock (_syncLocker)
        {
            if (_runningSync.Remove(item))
                ResumeBlockedThreads();

            if (_runningSync.Count == 0 && _pendingSync.Count == 0)
                _synchronized = true;
        }
    }
    private void ResumeBlockedThreads()
    {
        for (; _blockedThreadCount > 0; _blockedThreadCount--)
            _ = Task.Run(SyncThread);
    }
    private PendingSync? CreateRetry(PendingSync item)
    {
        var pair = item.Item;

        if (pair.Retry is { OnlyWhenEnabled: false })
            item.OnlyWhenEnabled = false;

        ClearFailure(pair);
        item.Attempt++;
        item.HasFailed = true;

        if (!pair.IsRemoved)
            _failedItems.Add(pair);

        if (item.Attempt > MaxAttempts || IsCanceled(item))
            return null;

        pair.Retry = new PendingSync(pair) { OnlyWhenEnabled = item.OnlyWhenEnabled, Attempt = item.Attempt };

        return pair.Retry;
    }
    private bool JoinRetry(PendingSync item)
    {
        if (!item.WaitsForRetry || item.Item.Retry is not { } retry)
            return false;

        retry.OnlyWhenEnabled &= item.OnlyWhenEnabled;
        retry.Completions.AddRange(item.Completions);
        item.Completions.Clear();
        MoveDependentPairs(retry);
        StartRetry(retry);

        return true;
    }
    private void MoveDependentPairs(PendingSync retry)
    {
        // A chained pair would copy the old content if it ran before the retry.
        var pairs = new List<Item> { retry.Item };

        foreach (var item in _pendingSync.Where(x => x.WaitsForRetry).ToList())
        {
            if (!pairs.Any(x => x != item.Item && IsSourceOf(x.Destination, item.Item)))
                continue;

            pairs.Add(item.Item);
            _pendingSync.Remove(item);
            item.Item.IsQueued = IsPending(item.Item);

            if (retry.Followers.FirstOrDefault(x => x.Item == item.Item) is { } follower)
                follower.Merge(item);
            else
                retry.Followers.Add(item);
        }
    }
    private void StartRetry(PendingSync retry)
    {
        lock (_syncLocker)
        {
            if (retry.IsScheduled)
                return;

            retry.IsScheduled = true;
            _ = RetryAsync(retry);
        }
    }
    private async Task RetryAsync(PendingSync retry)
    {
        await Task.Delay(GetRetryDelay(retry.Attempt)).ConfigureAwait(false);

        lock (_syncLocker)
        {
            if (retry.Item.Retry != retry)
                return;

            _ = Pending([retry, .. retry.Followers]);
            retry.Item.Retry = null;
        }
    }
    internal virtual int GetRetryDelay(int attempt) => Math.Max(1000, attempt * 500);
    private void ClearFailure(Item pair)
    {
        _failedItems.Remove(pair);

        if (pair.Retry is not { } retry)
            return;

        pair.Retry = null;

        // A caller can wait for the retry without a timeout, and it must not return while a pass of the pair still writes.
        if (_runningSync.FirstOrDefault(x => x.Item == pair && x.HasStarted && !x.HasFailed) is { } running)
            running.Completions.AddRange(retry.Completions);
        else
            CompleteSync(retry);

        if (retry.Followers.Count > 0)
            _ = Pending(retry.Followers);
    }

    private bool IsCanceled(PendingSync item) => item.Item.IsRemoved || item.OnlyWhenEnabled && !Enabled;
    private static bool IsSourceOf(FileSystemStructureLink destination, Item pair)
    {
        return destination.FileSystem == pair.Source.FileSystem
            && (LinkIdentity.NeedsWorkingDirectory(destination, pair.Source.FullName)
                || IsSameOrInside(destination, pair.Source, null)
                || IsSameOrInside(pair.Source, destination, null));
    }
    private static bool NeedsWorkingDirectory(IFileSystemLink changed, List<Item> items, List<FileSystemStructureLink> destinations)
    {
        if (changed is not FileSystemStructureLink link || items.All(x => x.Source.FileSystem != link.FileSystem))
            return false;

        return destinations.Any(x => IsSameOrInside(link, x, null))
            ? items.Any(x => LinkIdentity.NeedsWorkingDirectory(link, x.Source.FullName))
            : destinations.Any(x => LinkIdentity.NeedsWorkingDirectory(link, x.FullName));
    }
    private static bool IsKnownInSource(IFileSystemLink changed, FileSystemStructureLink source) =>
        changed is FileSystemStructureLink link
        && link.FileSystem == source.FileSystem
        && !LinkIdentity.NeedsWorkingDirectory(link, source.FullName)
        && (IsSameOrInside(link, source, null) || IsSameOrInside(source, link, null));
    private static bool IsOnlyInDestination(IFileSystemLink changed, FileSystemStructureLink source, List<FileSystemStructureLink> destinations, IFileSystemStructureLinkInfo? workingDirectory) =>
        changed is FileSystemStructureLink link
        && link.FileSystem == source.FileSystem
        && !IsSameOrInside(link, source, workingDirectory)
        && !IsSameOrInside(source, link, workingDirectory)
        && destinations.Any(x => IsSameOrInside(link, x, workingDirectory));
    private static bool IsSameOrInside(FileSystemStructureLink link, FileSystemStructureLink parent, IFileSystemStructureLinkInfo? workingDirectory)
    {
        if (link == parent)
            return true;

        if (LinkIdentity.NeedsWorkingDirectory(link, parent.FullName))
            (link, parent) = (LinkIdentity.ToAbsoluteLink(link, workingDirectory), LinkIdentity.ToAbsoluteLink(parent, workingDirectory));

        // A needless pass is harmless and a missed one leaves an old copy, so the letter case never separates two names.
        return PathUtils.IsParentDirectory(parent.FullName, link.FullName, link.FileSystem.DirectorySeparator, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    /// <summary>
    /// Releases all resources used by this.
    /// </summary>
    /// <param name="disposing"><see langword="true" /> to release both managed and unmanaged resources; <see langword="false" /> to release only unmanaged resources.</param>
    protected void Dispose(bool disposing)
    {
        if (!disposing)
            return;

        lock (_rootLocker)
        {
            if (_enabled)
                Stop(false);

            foreach (var watcher in _watchers)
            {
                try
                {
                    watcher.Watcher.Dispose();
                }
                catch
                {
                    // ignored
                }
            }

            _enabled = false;
            foreach (var item in _items)
                item.IsRemoved = true;

            lock (_syncLocker)
            {
                foreach (var item in _items)
                    ClearFailure(item);
            }

            _items.Clear();
            _watchers.Clear();
        }
    }

    private class Item
    {
        public FileSystemStructureLink Source { get; }
        public FileSystemStructureLink Destination { get; }
        public FileSystemSynchronizeMode Mode { get; }
        public object Locker { get; }
        public bool IsRemoved { get; set; }
        public bool IsQueued { get; set; }
        public bool IsSynchronized { get; set; }
        public PendingSync? Retry { get; set; }

        public Item(FileSystemStructureLink source, FileSystemStructureLink destination, FileSystemSynchronizeMode mode, object locker)
        {
            Source = source;
            Destination = destination;
            Mode = mode;
            Locker = locker;
        }
    }
    private class LinkWatcher
    {
        private Task<IFileSystemStructureLinkInfo?>? _workingDirectory;

        public IFileSystemLinkWatcher Watcher { get; }
        public List<Item> Related { get; } = [];

        public LinkWatcher(IFileSystemLinkWatcher watcher)
        {
            Watcher = watcher;
        }


        public Task<IFileSystemStructureLinkInfo?> GetWorkingDirectoryAsync()
        {
            // Only a known directory is kept, because the storage can be offline or still empty.
            if (_workingDirectory is { IsCompleted: true } and not { Status: TaskStatus.RanToCompletion, Result: not null })
                _workingDirectory = null;

            return _workingDirectory ??= Task.Run(() => Watcher.Link.FileSystem.ReadOperations.GetLinkInfo(PathUtils.CurrentSegment));
        }
    }
    private class PendingSync
    {
        public Item Item { get; }
        public bool OnlyWhenEnabled { get; set; }
        public int Attempt { get; set; }
        public bool WaitsForRetry { get; set; }
        public bool IsScheduled { get; set; }
        public bool HasStarted { get; set; }
        public bool HasFailed { get; set; }
        public List<PendingSync> Followers { get; } = [];
        public List<TaskCompletionSource<bool>> Completions { get; } = [new(TaskCreationOptions.RunContinuationsAsynchronously)];

        public PendingSync(Item item)
        {
            Item = item;
        }


        public void Merge(PendingSync other)
        {
            // A pass that waits for a retry does not start the count again.
            if (WaitsForRetry)
                Attempt = other.Attempt;
            else if (!other.WaitsForRetry)
                Attempt = Math.Min(Attempt, other.Attempt);

            OnlyWhenEnabled &= other.OnlyWhenEnabled;
            WaitsForRetry &= other.WaitsForRetry;
            Completions.AddRange(other.Completions);
        }
    }
}
