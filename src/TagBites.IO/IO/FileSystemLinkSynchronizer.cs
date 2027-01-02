using System.Diagnostics;
using TagBites.IO.Operations;

namespace TagBites.IO;

/// <summary>
/// Provides a synchronization mechanism for file systems.
/// </summary>
[PublicAPI]
public class FileSystemLinkSynchronizer : IDisposable
{
    private const int MaxRetries = 10;

    private readonly object _rootLocker = new();
    private readonly List<LinkPair> _pairs = [];
    private readonly List<LinkWatcher> _watchers = [];
    private bool _enabled;

    private readonly object _syncLocker = new();
    private readonly List<SyncPass> _waitingPasses = [];
    private readonly List<SyncPass> _runningPasses = [];
    private readonly List<LinkPair> _failedPairs = [];
    private bool _synchronized;
    private int _blockedWorkerCount;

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
                    StartWatching();
                else
                    StopWatching();

                lock (_syncLocker)
                    _enabled = value;

                if (value && _pairs.Count > 0)
                    Enqueue(_pairs.Select(x => new SyncPass(x) { OnlyWhenEnabled = true }));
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
    public bool? Synchronized => Enabled ? _synchronized && _failedPairs.Count == 0 : null;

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
        lock (_rootLocker)
        {
            if (FindPair(source, destination) != null)
                throw new ArgumentException("This pair is already registered.", nameof(source));

            var pair = new LinkPair(source, destination, mode);
            if (Enabled)
                StartWatching(pair);

            _pairs.Add(pair);

            if (Enabled)
                Enqueue([new SyncPass(pair) { OnlyWhenEnabled = true }]);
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
            var pair = FindPair(source, destination);
            if (pair == null)
                return false;

            _pairs.Remove(pair);

            lock (_syncLocker)
            {
                pair.IsRemoved = true;
                ClearFailure(pair);
            }

            if (Enabled)
                StopWatching(pair);
        }

        return true;
    }

    private LinkPair? FindPair(FileSystemStructureLink source, DirectoryLink destination) => _pairs.FirstOrDefault(x => x.Source == source && x.Destination == destination);

    private void StartWatching()
    {
        try
        {
            foreach (var pair in _pairs)
                StartWatching(pair);
        }
        catch (Exception ex)
        {
            StopWatching();
            throw new AggregateException(ex);
        }
    }
    private void StopWatching()
    {
        foreach (var pair in _pairs)
            StopWatching(pair);
    }
    private void StartWatching(LinkPair pair)
    {
        Watch(pair.Source, pair);

        if (pair.IsTwoWay)
            Watch(pair.Destination, pair);
    }
    private void StopWatching(LinkPair pair)
    {
        Unwatch(pair.Source, pair);

        if (pair.IsTwoWay)
            Unwatch(pair.Destination, pair);
    }

    private void Watch(FileSystemStructureLink link, LinkPair pair)
    {
        var watcher = FindWatcher(link);
        if (watcher == null)
        {
            watcher = new LinkWatcher(CreateWatcher(link));
            _watchers.Add(watcher);
        }

        watcher.Pairs.Add(pair);
    }
    private void Unwatch(FileSystemStructureLink link, LinkPair pair)
    {
        var watcher = FindWatcher(link);
        if (watcher == null)
            return;

        watcher.Pairs.Remove(pair);

        if (watcher.Pairs.Count == 0)
        {
            DisposeWatcher(watcher.Watcher);
            _watchers.Remove(watcher);
        }
    }
    private LinkWatcher? FindWatcher(FileSystemStructureLink link) => _watchers.FirstOrDefault(x => x.Link == link);
    private IFileSystemLinkWatcher CreateWatcher(FileSystemStructureLink link)
    {
        IFileSystemLinkWatcher? watcher = null;
        try
        {
            watcher = link is DirectoryLink directory
                ? directory.CreateWatcher(true)
                : link.CreateWatcher();
            watcher.Changed += Watcher_Changed;
            watcher.Created += Watcher_Changed;
            watcher.Deleted += Watcher_Changed;
            watcher.Moved += Watcher_Changed;

            return watcher;
        }
        catch
        {
            DisposeWatcher(watcher);
            throw;
        }
    }

    private void Watcher_Changed(object? sender, FileSystemLinkChangeEventArgs e)
    {
        if (Enabled)
            Task.Run(() => HandleChangeAsync(sender, e));
    }
    private async Task HandleChangeAsync(object? sender, FileSystemLinkChangeEventArgs e)
    {
        var changedLinks = e is FileSystemLinkMoveEventArgs move ? new[] { e.Link, move.Destination } : [e.Link];
        List<LinkPair> pairs;
        List<FileSystemStructureLink> destinations;
        Task<IFileSystemStructureLinkInfo?>? workingDirectoryTask;

        lock (_rootLocker)
        {
            if (!Enabled || _watchers.FirstOrDefault(x => x.Watcher == sender) is not { } watcher)
                return;

            pairs = watcher.Pairs.ToList();
            destinations = _pairs.Select(x => x.Destination).Where(x => x.FileSystem == watcher.Link.FileSystem).ToList();

            // The working directory cannot change the answer for these pairs, so they do not wait for it.
            var knownPairs = pairs.Where(x => changedLinks.Any(y => IsKnownInSource(y, x.Source))).ToList();
            EnqueueChanged(knownPairs);
            pairs.RemoveAll(knownPairs.Contains);

            workingDirectoryTask = changedLinks.Any(x => NeedsWorkingDirectory(x, pairs, destinations)) ? watcher.GetWorkingDirectoryAsync() : null;
        }

        IFileSystemStructureLinkInfo? workingDirectory = null;
        try
        {
            if (workingDirectoryTask != null)
                workingDirectory = await workingDirectoryTask.ConfigureAwait(false);
        }
        catch { /* The names are compared as they are. */ }

        EnqueueChanged(pairs.Where(x => changedLinks.Any(y => !IsOnlyInDestination(y, x.Source, destinations, workingDirectory))));
    }
    private void EnqueueChanged(IEnumerable<LinkPair> pairs)
    {
        lock (_syncLocker)
        {
            var changedPairs = pairs.ToList();
            var pairsToEnqueue = changedPairs.Where(x => !IsWaiting(x)).ToList();
            if (pairsToEnqueue.Count > 0)
                _ = Enqueue(pairsToEnqueue.Select(x => new SyncPass(x) { OnlyWhenEnabled = true }));
            else if (changedPairs.Count > 0)
            {
                // The worker that would take the waiting pass can be busy with another one.
                StartWorker();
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
        var tasks = JoinOrEnqueue(out var includesRunningPass);
        if (!Task.WaitAll(tasks, timeoutInMilliseconds) || !includesRunningPass)
            return;

        // A pass that had already started can miss a change reported before this call, the next pass includes it.
        var remainingTime = timeoutInMilliseconds < 0 ? timeoutInMilliseconds : Math.Max(0, timeoutInMilliseconds - (int)stopwatch.ElapsedMilliseconds);
        Task.WaitAll(GetActiveTasks(), remainingTime);
    }
    private Task[] JoinOrEnqueue(out bool includesRunningPass)
    {
        lock (_rootLocker)
        lock (_syncLocker)
        {
            var passesToJoin = _waitingPasses.Concat(_runningPasses).Where(CanJoin).ToList();
            var pairsToEnqueue = _pairs.Where(x => !(Enabled && x.IsSynchronized) && passesToJoin.All(y => y.Pair != x)).ToList();
            var tasks = passesToJoin.SelectMany(x => x.Completions).Select(x => (Task)x.Task).ToList();

            includesRunningPass = passesToJoin.Any(_runningPasses.Contains);

            if (pairsToEnqueue.Count > 0)
                tasks.Add(Enqueue(pairsToEnqueue.Select(x => new SyncPass(x) { OnlyWhenEnabled = Enabled, JoinsRetry = true })));

            return [.. tasks];
        }
    }
    private bool CanJoin(SyncPass pass)
    {
        // A removed pair gets no new pass, so the caller waits for the last one.
        if (pass.Pair.IsRemoved)
            return true;

        // A disabled synchronizer does not notice a change made during a running pass, so the caller needs a new one.
        return !IsCanceled(pass) && (Enabled || !_runningPasses.Contains(pass));
    }
    private Task[] GetActiveTasks()
    {
        lock (_syncLocker)
            return [.. _waitingPasses.Concat(_runningPasses).Where(x => !IsCanceled(x)).SelectMany(x => x.Completions).Select(x => x.Task)];
    }

    /// <summary>
    /// Asynchronously forces synchronization.
    /// </summary>
    /// <remarks>A handler of a file system event must not wait for the returned task, because the synchronization that raised the event cannot end before the handler returns.</remarks>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task ForceSyncAsync()
    {
        List<LinkPair> pairs;

        lock (_rootLocker)
            pairs = _pairs.ToList();

        return pairs.Count == 0
            ? Task.CompletedTask
            : Enqueue(pairs.Select(x => new SyncPass(x)));
    }

    private Task Enqueue(IEnumerable<SyncPass> passes)
    {
        lock (_syncLocker)
        {
            _synchronized = false;
            var completions = new List<Task>();

            foreach (var pass in passes)
            {
                pass.Pair.IsSynchronized = false;
                completions.AddRange(pass.Completions.Select(x => x.Task));

                if (FindPassToMerge(pass.Pair) is { } waitingPass)
                    waitingPass.Merge(pass);
                else
                    _waitingPasses.Add(pass);
            }

            StartWorker();

            return Task.WhenAll(completions);
        }
    }
    private SyncPass? FindPassToMerge(LinkPair pair)
    {
        var index = _waitingPasses.FindLastIndex(x => x.Pair == pair);
        if (index == -1)
            return null;

        // New content reaches the source after this pass, so the pair needs one more.
        var isTooEarly = _waitingPasses.Skip(index + 1).Any(x => x.Pair.WritesToSourceOf(pair));
        // Two pairs that write to each other would fill the queue without a limit.
        var hasTwoPasses = _waitingPasses.FindIndex(x => x.Pair == pair) != index;

        return isTooEarly && !hasTwoPasses ? null : _waitingPasses[index];
    }

    private void StartWorker() => _ = Task.Run(RunWaitingPasses);
    private void ResumeBlockedWorkers()
    {
        for (; _blockedWorkerCount > 0; _blockedWorkerCount--)
            StartWorker();
    }
    private void RunWaitingPasses()
    {
        while (TakeNextPass() is { } pass)
        {
            RunPass(pass);
            pass.Complete();
        }
    }
    private SyncPass? TakeNextPass()
    {
        lock (_syncLocker)
        {
            while (FindNextPass() is { } pass)
            {
                _waitingPasses.Remove(pass);
                _runningPasses.Add(pass);

                if (!IsCanceled(pass) && !TryJoinRetry(pass))
                    return pass;

                ReleasePass(pass);
                pass.Complete();
            }

            _blockedWorkerCount = Math.Min(_blockedWorkerCount + 1, _waitingPasses.Count);
            return null;
        }
    }
    private SyncPass? FindNextPass()
    {
        // Chained pairs run in the order of the queue, and a pair that waits for one of them does not stop the others.
        var earlierPairs = _runningPasses.Select(x => x.Pair).ToList();

        foreach (var pass in _waitingPasses)
        {
            if (IsCanceled(pass) || earlierPairs.All(pass.Pair.CanRunWith))
                return pass;

            earlierPairs.Add(pass.Pair);
        }

        return null;
    }
    private bool IsCanceled(SyncPass pass) => pass.Pair.IsRemoved || pass.OnlyWhenEnabled && !Enabled;
    private bool IsWaiting(LinkPair pair) => _waitingPasses.Any(x => x.Pair == pair);

    private void RunPass(SyncPass pass)
    {
        var pair = pass.Pair;

        try
        {
            // A two-way pair only counts as synchronized, because the mode is not implemented.
            if (pair.Mode == FileSystemSynchronizeMode.OneWay || pair.Mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting)
            {
                pair.Source.RefreshInfo();
                pair.Source.SyncWith(pair.Destination, pair.Mode);
            }
        }
        catch (Exception ex)
        {
            HandleFailure(pass, ex);
            return;
        }

        lock (_syncLocker)
        {
            pair.IsSynchronized = !IsWaiting(pair);
            ClearFailure(pair);
            ReleasePass(pass);
        }
    }
    private void HandleFailure(SyncPass pass, Exception exception)
    {
        var pair = pass.Pair;
        SyncPass? retry;

        lock (_syncLocker)
        {
            // The next pass of the pair can start when this lock ends, and it has to find the retry.
            retry = RegisterFailure(pass);

            // The handler can take long or wait for any pair, so the pass is released first and a new worker takes the queue.
            ReleasePass(pass);
            if (_waitingPasses.Count > 0)
                StartWorker();
        }

        if (SyncFailed is { } handler)
        {
            try { handler(this, new FileSystemLinkSyncFailedEventArgs(pair.Source, pair.Destination, exception, pass.Attempt, retry != null)); }
            catch { /* ignored */ }
        }

        if (retry != null)
            ScheduleRetry(retry);
    }
    private SyncPass? RegisterFailure(SyncPass pass)
    {
        var pair = pass.Pair;

        if (pair.Retry is { OnlyWhenEnabled: false })
            pass.OnlyWhenEnabled = false;

        ClearFailure(pair);
        pass.Attempt++;

        if (!pair.IsRemoved)
            _failedPairs.Add(pair);

        if (pass.Attempt > MaxRetries || IsCanceled(pass))
            return null;

        pair.Retry = new SyncPass(pair) { OnlyWhenEnabled = pass.OnlyWhenEnabled, Attempt = pass.Attempt };

        return pair.Retry;
    }
    private void ReleasePass(SyncPass pass)
    {
        _runningPasses.Remove(pass);
        ResumeBlockedWorkers();

        if (_runningPasses.Count == 0 && _waitingPasses.Count == 0)
            _synchronized = true;
    }

    private bool TryJoinRetry(SyncPass pass)
    {
        if (!pass.JoinsRetry || pass.Pair.Retry is not { } retry)
            return false;

        retry.Merge(pass);

        // The pass is completed next, but its callers have to wait for the retry.
        pass.Completions.Clear();
        MoveDependentPasses(retry);

        // A handler of SyncFailed can wait for the retry, which is otherwise scheduled only after the handler returns.
        ScheduleRetry(retry);

        return true;
    }
    private void MoveDependentPasses(SyncPass retry)
    {
        // A chained pair would copy the old content if it ran before the retry.
        var pairs = new List<LinkPair> { retry.Pair };

        foreach (var pass in _waitingPasses.Where(x => x.JoinsRetry).ToList())
        {
            if (!pairs.Any(x => x != pass.Pair && x.WritesToSourceOf(pass.Pair)))
                continue;

            pairs.Add(pass.Pair);
            _waitingPasses.Remove(pass);

            if (retry.DependentPasses.FirstOrDefault(x => x.Pair == pass.Pair) is { } dependentPass)
                dependentPass.Merge(pass);
            else
                retry.DependentPasses.Add(pass);
        }
    }
    private void ScheduleRetry(SyncPass retry)
    {
        lock (_syncLocker)
        {
            if (retry.IsScheduled)
                return;

            retry.IsScheduled = true;
            _ = RetryAsync(retry);
        }
    }
    private async Task RetryAsync(SyncPass retry)
    {
        await Task.Delay(GetRetryDelay(retry.Attempt)).ConfigureAwait(false);

        lock (_syncLocker)
        {
            if (retry.Pair.Retry != retry)
                return;

            _ = Enqueue([retry, .. retry.DependentPasses]);
            retry.Pair.Retry = null;
        }
    }
    internal virtual int GetRetryDelay(int attempt) => Math.Max(1000, attempt * 500);
    private void ClearFailure(LinkPair pair)
    {
        _failedPairs.Remove(pair);

        if (pair.Retry is not { } retry)
            return;

        pair.Retry = null;

        // A caller can wait for the retry without a timeout, and it must not return while a pass of the pair still writes.
        if (_runningPasses.FirstOrDefault(x => x.Pair == pair) is { } runningPass)
            runningPass.Completions.AddRange(retry.Completions);
        else
            retry.Complete();

        if (retry.DependentPasses.Count > 0)
            _ = Enqueue(retry.DependentPasses);
    }

    private static void DisposeWatcher(IFileSystemLinkWatcher? watcher)
    {
        try { watcher?.Dispose(); }
        catch { /* ignored */ }
    }

    private static bool NeedsWorkingDirectory(IFileSystemLink changed, List<LinkPair> pairs, List<FileSystemStructureLink> destinations)
    {
        if (changed is not FileSystemStructureLink link || pairs.All(x => x.Source.FileSystem != link.FileSystem))
            return false;

        return destinations.Any(x => IsSameOrInside(link, x, null))
            ? pairs.Any(x => LinkIdentity.NeedsWorkingDirectory(link, x.Source.FullName))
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
            foreach (var watcher in _watchers)
                DisposeWatcher(watcher.Watcher);

            lock (_syncLocker)
            {
                _enabled = false;

                foreach (var pair in _pairs)
                {
                    pair.IsRemoved = true;
                    ClearFailure(pair);
                }
            }

            _pairs.Clear();
            _watchers.Clear();
        }
    }

    private class LinkPair
    {
        public FileSystemStructureLink Source { get; }
        public FileSystemStructureLink Destination { get; }
        public FileSystemSynchronizeMode Mode { get; }
        public bool IsTwoWay => Mode == FileSystemSynchronizeMode.BothWaysUsingLastWriteTime;
        public bool IsRemoved { get; set; }
        public bool IsSynchronized { get; set; }
        public SyncPass? Retry { get; set; }

        public LinkPair(FileSystemStructureLink source, FileSystemStructureLink destination, FileSystemSynchronizeMode mode)
        {
            Source = source;
            Destination = destination;
            Mode = mode;
        }


        public bool CanRunWith(LinkPair other)
        {
            // A pair that is removed and added again during a copy is a new object, so the links are compared.
            var hasSameLinks = Source == other.Source && Destination == other.Destination;

            return !hasSameLinks && !WritesToSourceOf(other) && !other.WritesToSourceOf(this);
        }
        public bool WritesToSourceOf(LinkPair other)
        {
            // Names that need the working directory cannot be compared here, so the answer is yes, which only costs time.
            return Destination.FileSystem == other.Source.FileSystem
                && (LinkIdentity.NeedsWorkingDirectory(Destination, other.Source.FullName)
                    || IsSameOrInside(Destination, other.Source, null)
                    || IsSameOrInside(other.Source, Destination, null));
        }
    }
    private class LinkWatcher
    {
        private Task<IFileSystemStructureLinkInfo?>? _workingDirectory;

        public IFileSystemLinkWatcher Watcher { get; }
        public FileSystemStructureLink Link => (FileSystemStructureLink)Watcher.Link;
        public List<LinkPair> Pairs { get; } = [];

        public LinkWatcher(IFileSystemLinkWatcher watcher) => Watcher = watcher;


        public Task<IFileSystemStructureLinkInfo?> GetWorkingDirectoryAsync()
        {
            // Only a known directory is kept, because the storage can be offline or still empty.
            if (_workingDirectory is { IsCompleted: true } and not { Status: TaskStatus.RanToCompletion, Result: not null })
                _workingDirectory = null;

            return _workingDirectory ??= Task.Run(() => Link.FileSystem.ReadOperations.GetLinkInfo(PathUtils.CurrentSegment));
        }
    }
    private class SyncPass
    {
        public LinkPair Pair { get; }
        public bool OnlyWhenEnabled { get; set; }
        public int Attempt { get; set; }
        public bool JoinsRetry { get; set; }
        public bool IsScheduled { get; set; }
        public List<SyncPass> DependentPasses { get; } = [];
        public List<TaskCompletionSource<bool>> Completions { get; } = [new(TaskCreationOptions.RunContinuationsAsynchronously)];

        public SyncPass(LinkPair pair) => Pair = pair;


        public void Merge(SyncPass other)
        {
            // A pass that joins a retry does not start the count again.
            if (JoinsRetry)
                Attempt = other.Attempt;
            else if (!other.JoinsRetry)
                Attempt = Math.Min(Attempt, other.Attempt);

            OnlyWhenEnabled &= other.OnlyWhenEnabled;
            JoinsRetry &= other.JoinsRetry;
            Completions.AddRange(other.Completions);
        }
        public void Complete()
        {
            foreach (var completion in Completions)
                completion.SetResult(true);
        }
    }
}
