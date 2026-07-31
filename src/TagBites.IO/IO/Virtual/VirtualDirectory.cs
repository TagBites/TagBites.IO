using TagBites.IO.Systems;

#pragma warning disable CS1591

namespace TagBites.IO.Virtual;

[PublicAPI]
public class VirtualDirectory
{
    private bool _isUpToDate;
    private EntryCollection _entries;
    private readonly SemaphoreSlim _semaphore = new(1);

    public event EventHandler<VirtualDirectoryIsUpToDateEventArgs>? IsUpToDateResolve;
    public event EventHandler<VirtualDirectoryEntriesResolveEventArgs>? EntriesResolve;

    internal DirectoryLink? Root { get; private set; }
    public IList<VirtualDirectoryEntry> Entries => _entries;

    public DateTime CreateTime { get; set; }
    public DateTime ModifyTime { get; set; }

    public bool IsReadOnly => true;
    public bool IsHidden => false;

    public VirtualDirectory()
    {
        CreateTime = DateTime.Now;
        ModifyTime = CreateTime;
        _entries = new EntryCollection();
    }


    public void NeedRefresh() => _isUpToDate = false;

    internal async Task ResolveAsync()
    {
        if (IsUpToDateResolve == null && (EntriesResolve == null || _isUpToDate))
            return;

        await _semaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_isUpToDate)
            {
                if (IsUpToDateResolve is not { } uh)
                    return;

                var e = new VirtualDirectoryIsUpToDateEventArgs();
                uh(this, e);

                if (e.IsUpToDate)
                    return;
            }

            if (EntriesResolve is { } eh)
            {
                var e = new VirtualDirectoryEntriesResolveEventArgs { Entries = new EntryCollection() };
                eh(this, e);

                if (e.WaitForTask is { } task)
                    await task.ConfigureAwait(false);

                _entries = (EntryCollection)e.Entries;
            }

            _isUpToDate = true;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    internal object? Find(string name) => _entries.Find(name);

    public DirectoryLink ToDirectory()
    {
        if (Root == null)
        {
            _entries.IsReadOnlyInternal = true;
            Root = VirtualFileSystemOperations.CreateRoot(this);
        }

        return Root;
    }

    internal class EntryCollection : ListCollection<VirtualDirectoryEntry>
    {
        private readonly Dictionary<string, object> _entriesMap = new(StringComparer.OrdinalIgnoreCase);

        public override bool IsReadOnly => IsReadOnlyInternal;

        public bool IsReadOnlyInternal { get; set; }


        public object? Find(string name) => _entriesMap.TryGetValue(name, out var v) ? v : null;

        protected override void OnItemInserting(int index, VirtualDirectoryEntry item)
        {
            // Collisions are rejected before the item enters the list, so a failed insert leaves the collection untouched.
            foreach (var key in GetKeys(item))
                if (_entriesMap.ContainsKey(key))
                    throw new ArgumentException($"Name or alias '{key}' is already registered.", nameof(item));

            base.OnItemInserting(index, item);
        }
        protected override void OnItemInserted(int index, VirtualDirectoryEntry item)
        {
            foreach (var key in GetKeys(item))
                _entriesMap[key] = item.Value;

            base.OnItemInserted(index, item);
        }
        protected override void OnItemRemoved(int index, VirtualDirectoryEntry item)
        {
            base.OnItemRemoved(index, item);

            // Aliases are registered together with the name, so they have to be dropped together with it - otherwise they keep resolving to a removed entry.
            foreach (var key in GetKeys(item))
                _entriesMap.Remove(key);
        }

        private static IEnumerable<string> GetKeys(VirtualDirectoryEntry item)
        {
            yield return item.Name;

            foreach (var alias in item.Aliases)
                yield return alias;
        }
    }
}
