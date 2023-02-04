using TagBites.IO.Systems;

#pragma warning disable CS1591

namespace TagBites.IO.Virtual;

[PublicAPI]
public class VirtualDirectory
{
    private bool _isUpToDate;
    private EntryCollection _entries;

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

    internal Task ResolveAsync()
    {
        if (_isUpToDate)
        {
            if (IsUpToDateResolve is not { } eh)
                return Task.CompletedTask;

            var e = new VirtualDirectoryIsUpToDateEventArgs();
            eh(this, e);

            if (e.IsUpToDate)
                return Task.CompletedTask;
        }

        return ResolveCoreAsync();
    }
    private async Task ResolveCoreAsync()
    {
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

    internal object? Find(string name) => _entries.Find(name);

    public DirectoryLink ToDirectory()
    {
        if (Root is null)
        {
            _entries.IsReadOnlyInternal = true;
            Root = VirtualFileSystemOperations.CreateRoot(this);
        }

        return Root;
    }

    internal class EntryCollection : ListCollection<VirtualDirectoryEntry>
    {
        private int _findCount;
        private Dictionary<string, object>? _entriesMap;

        public override bool IsReadOnly => IsReadOnlyInternal;

        public bool IsReadOnlyInternal { get; set; }


        public object? Find(string name)
        {
            var entries = this;

            if (_entriesMap == null && entries.Count > 10 && _findCount++ >= 2)
            {
                var map = new Dictionary<string, object>();

                foreach (var entry in entries)
                    if (!map.ContainsKey(entry.Name))
                        map.Add(entry.Name, entry.Value!);

                _entriesMap = map;
            }

            if (_entriesMap != null)
                return _entriesMap.TryGetValue(name, out var v) ? v : null;

            // ReSharper disable once LoopCanBeConvertedToQuery
            // ReSharper disable once ForCanBeConvertedToForeach
            for (var i = 0; i < entries.Count; i++)
                if (entries[i].Name == name)
                    return entries[i].Value;

            return null;
        }

        protected override void OnItemInserting(int index, VirtualDirectoryEntry item)
        {
            base.OnItemInserting(index, item);

            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            if (item.Value == null)
                throw new ArgumentNullException(nameof(item));

            //if(item.Value is VirtualDirectory { Parent: {} })
            //    throw new ArgumentException("", nameof(item));
        }
    }
}
