namespace TagBites.Utils;

internal class ListCollection<T> : IList<T>, IList
{
    private readonly IList<T> _list;

    public virtual bool IsReadOnly => _list.IsReadOnly;
    public int Count => _list.Count;

    public T this[int index]
    {
        get => _list[index];
        set
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));
            if (index < 0 || index >= Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            ThrowIfReadOnly();

            var old = _list[index];
            if (!EqualityComparer<T>.Default.Equals(old, value))
                SetCore(index, old, value);
        }
    }

    public ListCollection()
    {
        _list = new List<T>();
    }
    public ListCollection(IList<T> container)
    {
        _list = container ?? throw new ArgumentNullException(nameof(container));
    }


    public int IndexOf(T item)
    {
        return _list.IndexOf(item);
    }
    public bool Contains(T item)
    {
        return _list.Contains(item);
    }
    public void CopyTo(T[] array, int arrayIndex)
    {
        _list.CopyTo(array, arrayIndex);
    }

    public void Move(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= Count)
            throw new ArgumentOutOfRangeException(nameof(oldIndex));
        if (newIndex < 0 || newIndex >= Count)
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        ThrowIfReadOnly();

        MoveCore(oldIndex, newIndex, _list[oldIndex]);
    }
    public void Add(T item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        ThrowIfReadOnly();

        InsertCore(Count, item);
    }
    public void AddRange(IEnumerable<T> items)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));
        ThrowIfReadOnly();

        AddRangeCore(items);
    }
    public void Insert(int index, T item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        if (index < 0 || index > Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        ThrowIfReadOnly();

        InsertCore(index, item);
    }
    public bool Remove(T item)
    {
        ThrowIfReadOnly();

        var index = IndexOf(item);
        if (index >= 0)
        {
            RemoveCore(index, item);
            return true;
        }

        return false;
    }
    public void RemoveAt(int index)
    {
        if (index < 0 || index >= Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        ThrowIfReadOnly();

        RemoveCore(index, _list[index]);
    }
    public void Clear()
    {
        ThrowIfReadOnly();

        if (_list.Count > 0)
            ClearCore();
    }

    protected virtual void MoveCore(int oldIndex, int newIndex, T item)
    {
        _list.RemoveAt(oldIndex);
        _list.Insert(newIndex, item);

        OnCollectionChanged();
    }
    protected virtual void AddRangeCore(IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            if (item == null)
                // ReSharper disable once NotResolvedInText
                throw new ArgumentOutOfRangeException("items[i]");

            var index = Count;
            OnItemInserting(index, item);
            _list.Insert(index, item);
            OnItemInserted(index, item);
        }

        OnCollectionChanged();
    }
    protected virtual void InsertCore(int index, T item)
    {
        OnItemInserting(index, item);

        _list.Insert(index, item);

        OnItemInserted(index, item);
        OnCollectionChanged();
    }
    protected virtual void RemoveCore(int index, T item)
    {
        OnItemRemoving(index, item);

        _list.RemoveAt(index);

        OnItemRemoved(index, item);
        OnCollectionChanged();
    }
    protected virtual void SetCore(int index, T old, T value)
    {
        OnItemRemoving(index, old);
        OnItemInserting(index, value);

        _list[index] = value;

        OnItemRemoved(index, old);
        OnItemInserted(index, value);
        OnCollectionChanged();
    }
    protected virtual void ClearCore()
    {
        if (Count > 0)
        {
            do
            {
                var index = Count - 1;
                var item = _list[index];

                OnItemRemoving(index, item);
                _list.RemoveAt(index);
                OnItemRemoved(index, item);
            }
            while (Count > 0);

            OnCollectionChanged();
        }
    }

    protected virtual void OnItemInserting(int index, T item) { }
    protected virtual void OnItemInserted(int index, T item) { }
    protected virtual void OnItemRemoving(int index, T item) { }
    protected virtual void OnItemRemoved(int index, T item) { }
    protected virtual void OnCollectionChanged() { }

    public IEnumerator<T> GetEnumerator() => _list.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void ThrowIfReadOnly()
    {
        if (IsReadOnly)
            throw new NotSupportedException();
    }

    #region IList

    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => ((ICollection)_list).SyncRoot;
    bool IList.IsFixedSize => IsReadOnly;

    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = (T)value!;
    }


    bool IList.Contains(object? value)
    {
        return ((IList)this).IndexOf(value) != -1;
    }
    int IList.IndexOf(object? value)
    {
        if (value is T item)
            return IndexOf(item);

        return -1;
    }

    void ICollection<T>.Add(T item)
    {
        Add(item);
    }
    void IList<T>.Insert(int index, T item)
    {
        Insert(index, item);
    }

    int IList.Add(object? value)
    {
        var index = Count;
        Add((T)value!);
        return index;
    }
    void IList.Insert(int index, object? value)
    {
        Insert(index, (T)value!);
    }

    void IList.Remove(object? value)
    {
        if (value is T item)
            Remove(item);
    }
    void IList.RemoveAt(int index)
    {
        RemoveAt(index);
    }
    void IList.Clear()
    {
        Clear();
    }

    void ICollection.CopyTo(Array array, int arrayIndex)
    {
        ((IList)_list).CopyTo(array, arrayIndex);
    }

    #endregion
}
