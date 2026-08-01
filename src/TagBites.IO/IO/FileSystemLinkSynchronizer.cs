namespace TagBites.IO;

/// <summary>
/// Provides synchronization mechanism for file systems.
/// </summary>
[PublicAPI]
public class FileSystemLinkSynchronizer : IDisposable
{
    private const int MaxAttempts = 10;

    private readonly object _rootLocker = new();
    private readonly object _synchLocker = new();
    private readonly List<Item> _items = new();
    private readonly List<LinkWatcher> _watchers = new();
    private bool _enabled;
    private bool _synchronized;
    private Task? _synchTask;
    private readonly LinkedList<PendingSynch> _pendingSynch = new();

    /// <summary>
    /// Occurs when a synchronization attempt fails.
    /// </summary>
    /// <remarks>
    /// A failed pair is retried up to ten times before it is abandoned, and the event is raised for every attempt.
    /// Handlers run on the background synchronization thread, and an exception thrown by a handler is ignored so
    /// that it cannot stop the synchronizer.
    /// </remarks>
    public event EventHandler<FileSystemLinkSyncFailedEventArgs>? SyncFailed;

    /// <summary>
    /// Gets or sets a value indicating whether the synchronizer is enabled.
    /// <returns><see langword="true" /> if the synchronizer is enabled; otherwise, <see langword="false" />.</returns>
    /// </summary>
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
            }
        }
    }
    /// <summary>
    /// Gets nullable boolean a value indicating whether the files and directories are synchronized.
    /// </summary>
    /// <returns><see langword="true" /> if the files and directories are synchronized; otherwise, <see langword="false" />. If no value is set, returns a null reference.</returns>
    public bool? Synchronized => Enabled ? _synchronized : null;

    /// <summary>
    ///
    /// </summary>
    ~FileSystemLinkSynchronizer()
    {
        Dispose(false);
    }


    /// <summary>
    /// Adds pair file/directory and directory to synchronization list with specified synchronization mode.
    /// </summary>
    /// <param name="source">The link to source the file/directory.</param>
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

            item = new Item(source, destination, mode);
            _items.Add(item);

            if (Enabled)
                StartPair(item);
        }

        if (Enabled)
        {
            var synch = new PendingSynch(item) { OnlyWhenEnabled = true };
            Pending(new[] { synch });
        }
    }
    /// <summary>
    /// Removes pair file/directory and directory from synchronization list.
    /// </summary>
    /// <param name="source">The link to source the file/directory.</param>
    /// <param name="destination">The link to the destination directory</param>
    /// <returns><see langword="true" /> if the removing was completed correctly; otherwise, <see langword="false" />.</returns>
    public bool Remove(FileSystemStructureLink source, DirectoryLink destination)
    {
        lock (_rootLocker)
        {
            var index = _items.FindIndex(x => x.Source == source && x.Destination == destination);
            if (index == -1)
                return false;

            var item = _items[index];
            _items.RemoveAt(index);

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
                exceptions = new List<Exception> { ex };

                for (--i; i >= 0; i--)
                {
                    try
                    {
                        StopPair(item);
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

        if (_items.Count > 0)
            ForceSyncAsyncCore(true);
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
                    exceptions ??= new List<Exception>();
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
                watcher = source.CreateWatcher();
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
        {
            Task.Run(() =>
            {
                List<Item>? items = null;

                lock (_rootLocker)
                    if (Enabled)
                        items = _watchers.FirstOrDefault(x => x.Watcher == sender)?.Related.ToList();

                if (items != null)
                {
                    var pendingSynch = items.Select(x => new PendingSynch(x) { Change = e, OnlyWhenEnabled = true });
                    Pending(pendingSynch);
                }
            });
        }
    }

    /// <summary>
    /// Waits for synchronization.
    /// </summary>
    public void WaitForSync() => WaitForSync(-1);
    /// <summary>
    /// Waits for synchronization for specified timeout.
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
    /// Waits for synchronization for specified timeout in milliseconds.
    /// </summary>
    /// <param name="timeoutInMilliseconds">The synchronization timeout in milliseconds.</param>
    public void WaitForSync(int timeoutInMilliseconds)
    {
        if (Synchronized == true)
            return;

        Task? task;
        lock (_synchLocker)
            task = _synchTask;

        Task.WaitAll(new[] { task ?? ForceSyncAsync() }, timeoutInMilliseconds);
    }

    /// <summary>
    /// Asynchronously forces synchronization.
    /// </summary>
    /// <returns>The task object representing the asynchronous operation.</returns>
    public Task ForceSyncAsync() => ForceSyncAsyncCore(false);
    private Task ForceSyncAsyncCore(bool onlyWhenEnabled)
    {
        List<Item> items;

        lock (_rootLocker)
            items = _items.ToList();

        if (items.Count == 0)
            return Task.CompletedTask;

        return Task.Run(() =>
        {
            if (onlyWhenEnabled && !Enabled)
                return;

            var syncs = items
                .Select(x => new PendingSynch(x) { OnlyWhenEnabled = onlyWhenEnabled })
                .ToList();
            var task = Pending(syncs);

            Task.WaitAll(task);
        });
    }

    private Task Pending(IEnumerable<PendingSynch> sync)
    {
        lock (_synchLocker)
        {
            _synchronized = false;
            foreach (var item in sync)
                _pendingSynch.AddLast(item);

            if (_pendingSynch.Count > 0 || _synchTask == null)
                _synchTask = Task.Run(SynchThread);

            return _synchTask ?? Task.CompletedTask;
        }
    }
    private async void SynchThread()
    {
        while (true)
        {
            // Find next task
            PendingSynch item;

            lock (_synchLocker)
            {
                if (_pendingSynch.Count == 0)
                {
                    _synchronized = true;
                    _synchTask = null;
                    return;
                }

                item = _pendingSynch.First!.Value;
                _pendingSynch.RemoveFirst();

                if (item.OnlyWhenEnabled && !Enabled)
                    continue;

                // Remove the same in queue
                var node = _pendingSynch.First;
                while (node != null)
                {
                    var next = node.Next;

                    if (node.Value.Item.Source == item.Item.Source
                        && node.Value.Item.Destination == item.Item.Destination
                        && (item.Change == null || node.Value.Change == item.Change))
                    {
                        _pendingSynch.Remove(node);
                    }

                    node = next;
                }
            }

            // Synch
            await SynchPair(item).ConfigureAwait(false);
        }
    }
    private async Task SynchPair(PendingSynch item)
    {
        if (item.Attempt > 0)
            await Task.Delay(Math.Max(1000, item.Attempt * 500)).ConfigureAwait(false);

        var pair = item.Item;
        var source = pair.Source;
        var destination = pair.Destination;

        try
        {
            if (pair.Mode == FileSystemSynchronizeMode.OneWay || pair.Mode == FileSystemSynchronizeMode.OneWayWithRemoveNotExisting)
            {
                source.SyncWith(destination, pair.Mode);
            }
        }
        catch (Exception exception)
        {
            item.Attempt++;

            var willRetry = item.Attempt <= MaxAttempts;

            if (SyncFailed is { } handler)
            {
                try { handler(this, new FileSystemLinkSyncFailedEventArgs(source, destination, exception, item.Attempt, willRetry)); }
                catch { /* ignored */ }
            }

            if (!willRetry)
                return;

#pragma warning disable 4014
            Pending(new[] { item });
#pragma warning restore 4014
        }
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

            _items.Clear();
            _watchers.Clear();
        }
    }

    private class Item
    {
        public FileSystemStructureLink Source { get; }
        public FileSystemStructureLink Destination { get; }
        public FileSystemSynchronizeMode Mode { get; }

        public Item(FileSystemStructureLink source, FileSystemStructureLink destination, FileSystemSynchronizeMode mode)
        {
            Source = source;
            Destination = destination;
            Mode = mode;
        }
    }
    private class LinkWatcher
    {
        public IFileSystemLinkWatcher Watcher { get; }
        public List<Item> Related { get; } = new();

        public LinkWatcher(IFileSystemLinkWatcher watcher)
        {
            Watcher = watcher;
        }
    }
    private class PendingSynch
    {
        public FileSystemLinkChangeEventArgs? Change { get; set; }

        public Item Item { get; }
        public bool OnlyWhenEnabled { get; set; }
        public int Attempt { get; set; }

        public PendingSynch(Item item)
        {
            Item = item;
        }
    }
}
