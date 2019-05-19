using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TagBites.IO
{
    public class FileSystemLinkSynchronizer : IDisposable
    {
        private readonly object RootLocker = new object();
        private readonly object SynchLocker = new object();
        private readonly List<Item> m_items = new List<Item>();
        private readonly List<LinkWatcher> m_watchers = new List<LinkWatcher>();
        private bool _enabled;
        private bool m_synchronized;
        private Task m_synchTask;
        private readonly LinkedList<PendingSynch> m_pendingSynch = new LinkedList<PendingSynch>();

        public bool Enabled
        {
            get => _enabled;
            set
            {
                lock (RootLocker)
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
        public bool? Synchronized => Enabled ? m_synchronized : (bool?)null;

        ~FileSystemLinkSynchronizer()
        {
            Dispose(false);
        }


        public void Add(FileSystemStructureLink source, DirectoryLink destination, FileSystemSynchronizeMode mode)
        {
            Item item;

            lock (RootLocker)
            {
                item = m_items.FirstOrDefault(x => x.Source == source && x.Destination == destination);
                if (item != null)
                    throw new Exception("This pair is already registered.");

                item = new Item() { Source = source, Destination = destination, Mode = mode };
                m_items.Add(item);

                if (Enabled)
                    StartPair(item);
            }

            if (Enabled)
            {
                var synch = new PendingSynch() { Item = item, OnlyWhenEnabled = true };
                Pending(new[] { synch });
            }
        }
        public bool Remove(FileSystemStructureLink source, DirectoryLink destination)
        {
            lock (RootLocker)
            {
                var index = m_items.FindIndex(x => x.Source == source && x.Destination == destination);
                if (index == -1)
                    return false;

                var item = m_items[index];
                m_items.RemoveAt(index);

                if (Enabled)
                    StopPair(item);
            }

            return true;
        }

        private void Start()
        {
            List<Exception> exceptions = null;

            for (var i = 0; i < m_items.Count; i++)
            {
                var item = m_items[i];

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

            if (m_items.Count > 0)
                ForceSyncAsyncCore(true);
        }
        private void Stop(bool throwExceptions = true)
        {
            List<Exception> exceptions = null;

            foreach (var item in m_items)
                try
                {
                    StopPair(item);
                }
                catch (Exception ex)
                {
                    if (throwExceptions)
                    {
                        if (exceptions == null)
                            exceptions = new List<Exception>();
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

        private LinkWatcher GetWatcher(FileSystemStructureLink source, bool create = false)
        {
            var item = m_watchers.FirstOrDefault(x => (FileSystemStructureLink)x.Watcher.Link == source);
            if (item == null && create)
            {
                IFileSystemLinkWatcher watcher = null;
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

                item = new LinkWatcher { Watcher = watcher };
                m_watchers.Add(item);
            }

            return item;
        }
        private void CreateWatcher(FileSystemStructureLink source, Item related)
        {
            var watcher = GetWatcher(source, true);
            watcher.Related.Add(related);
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

                m_watchers.Remove(watcher);
            }
        }

        private void Watcher_Changed(object sender, FileSystemLinkChangeEventArgs e)
        {
            if (Enabled)
            {
                Task.Run(() =>
                {
                    List<Item> items = null;

                    lock (RootLocker)
                        if (Enabled)
                            items = m_watchers.FirstOrDefault(x => x.Watcher == sender)?.Related.ToList();

                    if (items != null)
                    {
                        var pendingSynch = items.Select(x => new PendingSynch { Item = x, Change = e, OnlyWhenEnabled = true });
                        Pending(pendingSynch);
                    }
                });
            }
        }

        public void WaitForSync() => WaitForSync(-1);
        public void WaitForSync(TimeSpan timeout)
        {
            var totalMilliseconds = (long)timeout.TotalMilliseconds;
            if (totalMilliseconds < -1L || totalMilliseconds > (long)int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(timeout));

            WaitForSync((int)totalMilliseconds);
        }
        public void WaitForSync(int timeoutInMilliseconds)
        {
            if (Synchronized == true)
                return;

            Task task;
            lock (SynchLocker)
                task = m_synchTask;

            Task.WaitAll(new[] { task ?? ForceSyncAsync() }, timeoutInMilliseconds);
        }

        public Task ForceSyncAsync() => ForceSyncAsyncCore(false);
        private Task ForceSyncAsyncCore(bool onlyWhenEnabled)
        {
            List<Item> items;

            lock (RootLocker)
                items = m_items.ToList();

            if (items.Count == 0)
                return Task.FromResult<object>(null);

            return Task.Run(() =>
            {
                if (onlyWhenEnabled && !Enabled)
                    return;

                var syncs = items
                    .Select(x => new PendingSynch() { Item = x, OnlyWhenEnabled = onlyWhenEnabled })
                    .ToList();
                var task = Pending(syncs);

                if (task != null)
                    Task.WaitAll(task);
            });
        }

        private Task Pending(IEnumerable<PendingSynch> sync)
        {
            lock (SynchLocker)
            {
                m_synchronized = false;
                foreach (var item in sync)
                    m_pendingSynch.AddLast(item);

                if (m_pendingSynch.Count > 0 || m_synchTask == null)
                    m_synchTask = Task.Run((Action)SynchThread);

                return m_synchTask ?? Task.FromResult<object>(null);
            }
        }
        private async void SynchThread()
        {
            while (true)
            {
                // Find next task
                PendingSynch item;

                lock (SynchLocker)
                {
                    if (m_pendingSynch.Count == 0)
                    {
                        m_synchronized = true;
                        m_synchTask = null;
                        return;
                    }

                    item = m_pendingSynch.First.Value;
                    m_pendingSynch.RemoveFirst();

                    if (item.OnlyWhenEnabled && !Enabled)
                        continue;

                    // Remove the same in queue
                    var node = m_pendingSynch.First;
                    while (node != null)
                    {
                        var next = node.Next;

                        if (node.Value.Item.Source == item.Item.Source
                            && node.Value.Item.Destination == item.Item.Destination
                            && (item.Change == null || node.Value.Change == item.Change))
                        {
                            m_pendingSynch.Remove(node);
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
            catch
            {
                // TODO replace with exception handler
                item.Attempt++;
                if (item.Attempt > 10)
                    return;

#pragma warning disable 4014
                Pending(new[] { item });
#pragma warning restore 4014
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected void Dispose(bool disposing)
        {
            lock (RootLocker)
            {
                if (_enabled)
                    Stop(false);

                foreach (var watcher in m_watchers)
                {
                    try
                    {
                        watcher.Watcher.Dispose();
                    }
                    catch
                    {
                        // Ingored
                    }
                }

                m_items.Clear();
                m_watchers.Clear();
            }
        }

        private class Item
        {
            public FileSystemStructureLink Source;
            public FileSystemStructureLink Destination;
            public FileSystemSynchronizeMode Mode;
        }
        private class LinkWatcher
        {
            public IFileSystemLinkWatcher Watcher;
            public List<Item> Related = new List<Item>();
        }
        private class PendingSynch
        {
            public Item Item;
            public FileSystemLinkChangeEventArgs Change;
            public bool OnlyWhenEnabled;
            public int Attempt;
        }
    }
}
