using TagBites.Utils;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(ListCollection<>))]
public class ListCollectionTests
{
    [Fact]
    public void Constructor_NullContainer_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ListCollection<string>(null!));
    }

    [Fact]
    public void Constructor_Container_IsUsedAsBackingStore()
    {
        var container = new List<string> { "a" };
        _ = new ListCollection<string>(container) { "b" };

        Assert.Equal(["a", "b"], container);
    }

    [Fact]
    public void Add_AppendsAtEnd()
    {
        var collection = new ListCollection<string> { "a", "b" };

        Assert.Equal(["a", "b"], collection);
    }

    [Fact]
    public void Add_Null_ThrowsArgumentNullException()
    {
        var collection = new ListCollection<string>();

        Assert.Throws<ArgumentNullException>(() => collection.Add(null!));
    }

    [Fact]
    public void AddRange_AppendsAllItems()
    {
        var collection = new ListCollection<string> { "a" };

        collection.AddRange(["b", "c"]);

        Assert.Equal(["a", "b", "c"], collection);
    }

    [Fact]
    public void AddRange_Null_ThrowsArgumentNullException()
    {
        var collection = new ListCollection<string>();

        Assert.Throws<ArgumentNullException>(() => collection.AddRange(null!));
    }

    [Fact]
    public void AddRange_NullItem_ThrowsAndKeepsItemsAddedBefore()
    {
        var collection = new ListCollection<string>();

        Assert.Throws<ArgumentOutOfRangeException>(() => collection.AddRange(["a", null!, "c"]));
        Assert.Equal(["a"], collection);
    }

    [Fact]
    public void Insert_PlacesItemAtIndex()
    {
        var collection = new ListCollection<string> { "a", "c" };

        collection.Insert(1, "b");

        Assert.Equal(["a", "b", "c"], collection);
    }

    [Fact]
    public void Insert_AtCount_AppendsAtEnd()
    {
        var collection = new ListCollection<string> { "a" };

        collection.Insert(1, "b");

        Assert.Equal(["a", "b"], collection);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Insert_IndexOutOfRange_ThrowsArgumentOutOfRangeException(int index)
    {
        var collection = new ListCollection<string> { "a" };

        Assert.Throws<ArgumentOutOfRangeException>(() => collection.Insert(index, "b"));
    }

    [Fact]
    public void Insert_Null_ThrowsArgumentNullException()
    {
        var collection = new ListCollection<string>();

        Assert.Throws<ArgumentNullException>(() => collection.Insert(0, null!));
    }

    [Fact]
    public void Remove_ExistingItem_RemovesAndReturnsTrue()
    {
        var collection = new ListCollection<string> { "a", "b" };

        Assert.True(collection.Remove("a"));
        Assert.Equal(["b"], collection);
    }

    [Fact]
    public void Remove_MissingItem_ReturnsFalse()
    {
        var collection = new ListCollection<string> { "a" };

        Assert.False(collection.Remove("b"));
        Assert.Equal(["a"], collection);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void RemoveAt_IndexOutOfRange_ThrowsArgumentOutOfRangeException(int index)
    {
        // ReSharper disable once CollectionNeverQueried.Local
        var collection = new ListCollection<string> { "a" };

        Assert.Throws<ArgumentOutOfRangeException>(() => collection.RemoveAt(index));
    }

    [Fact]
    public void Clear_RemovesAllItems()
    {
        var collection = new ListCollection<string> { "a", "b" };

        collection.Clear();

        Assert.Empty(collection);
    }

    [Fact]
    public void Move_ChangesItemPosition()
    {
        var collection = new ListCollection<string> { "a", "b", "c" };

        collection.Move(0, 2);

        Assert.Equal(["b", "c", "a"], collection);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(2, 0)]
    [InlineData(0, 2)]
    public void Move_IndexOutOfRange_ThrowsArgumentOutOfRangeException(int oldIndex, int newIndex)
    {
        var collection = new ListCollection<string> { "a", "b" };

        Assert.Throws<ArgumentOutOfRangeException>(() => collection.Move(oldIndex, newIndex));
    }

    [Fact]
    public void Indexer_Set_ReplacesItem()
    {
        var collection = new ListCollection<string> { "a" };

        collection[0] = "b";

        Assert.Equal(["b"], collection);
    }

    [Fact]
    public void Indexer_SetNull_ThrowsArgumentNullException()
    {
        // ReSharper disable once CollectionNeverQueried.Local
        var collection = new ListCollection<string> { "a" };

        Assert.Throws<ArgumentNullException>(() => collection[0] = null!);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Indexer_SetIndexOutOfRange_ThrowsArgumentOutOfRangeException(int index)
    {
        // ReSharper disable once CollectionNeverQueried.Local
        var collection = new ListCollection<string> { "a" };

        Assert.Throws<ArgumentOutOfRangeException>(() => collection[index] = "b");
    }

    [Fact]
    public void IndexOfAndContains_MatchBackingStore()
    {
        var collection = new ListCollection<string> { "a", "b" };

        Assert.Equal(1, collection.IndexOf("b"));
        Assert.Equal(-1, collection.IndexOf("c"));

        // Through locals, otherwise xUnit2017 rewrites the calls into the enumerating Assert.Contains overload.
        var contained = collection.Contains("a");
        var missing = collection.Contains("c");

        Assert.True(contained);
        Assert.False(missing);
    }

    [Fact]
    public void RemoveAt_ExistingIndex_RemovesItem()
    {
        var collection = new ListCollection<string> { "a", "b", "c" };

        collection.RemoveAt(1);

        Assert.Equal(["a", "c"], collection);
    }

    [Fact]
    public void CopyTo_WritesItemsAtOffset()
    {
        var collection = new ListCollection<string> { "a", "b" };
        var target = new string[3];

        collection.CopyTo(target, 1);

        Assert.Equal(new[] { null, "a", "b" }, target);
    }

    [Fact]
    public void Insert_RaisesHooksInOrder()
    {
        // ReSharper disable once CollectionNeverQueried.Local
        var collection = new RecordingListCollection { "a" };

        Assert.Equal(["inserting:0:a", "inserted:0:a", "changed"], collection.Events);
    }

    [Fact]
    public void Remove_RaisesHooksInOrder()
    {
        var collection = new RecordingListCollection { "a" };
        collection.Events.Clear();

        collection.Remove("a");

        Assert.Equal(["removing:0:a", "removed:0:a", "changed"], collection.Events);
    }

    [Fact]
    public void Indexer_Set_RaisesRemoveAndInsertHooks()
    {
        var collection = new RecordingListCollection { "a" };
        collection.Events.Clear();

        collection[0] = "b";

        Assert.Equal(["removing:0:a", "inserting:0:b", "removed:0:a", "inserted:0:b", "changed"], collection.Events);
    }

    [Fact]
    public void Indexer_SetEqualValue_RaisesNoHooks()
    {
        var collection = new RecordingListCollection { "a" };
        collection.Events.Clear();

        collection[0] = "a";

        Assert.Empty(collection.Events);
    }

    [Fact]
    public void Clear_RaisesRemoveHooksForEachItemAndChangesOnce()
    {
        var collection = new RecordingListCollection { "a", "b" };
        collection.Events.Clear();

        collection.Clear();

        Assert.Equal(["removing:1:b", "removed:1:b", "removing:0:a", "removed:0:a", "changed"], collection.Events);
    }

    [Fact]
    public void Clear_Empty_RaisesNoHooks()
    {
        var collection = new RecordingListCollection();

        collection.Clear();

        Assert.Empty(collection.Events);
    }

    [Fact]
    public void AddRange_RaisesChangedOnce()
    {
        var collection = new RecordingListCollection();

        collection.AddRange(["a", "b"]);

        Assert.Equal(1, collection.Events.Count(x => x == "changed"));
    }

    [Fact]
    public void Move_RaisesChangedWithoutItemHooks()
    {
        var collection = new RecordingListCollection { "a", "b" };
        collection.Events.Clear();

        collection.Move(0, 1);

        Assert.Equal(["changed"], collection.Events);
    }

    [Fact]
    public void ReadOnly_MutatingMembers_ThrowNotSupportedException()
    {
        var collection = new ReadOnlyListCollection { "a" };
        collection.Locked = true;

        Assert.Throws<NotSupportedException>(() => collection.Add("b"));
        Assert.Throws<NotSupportedException>(() => collection.AddRange(["b"]));
        Assert.Throws<NotSupportedException>(() => collection.Insert(0, "b"));
        Assert.Throws<NotSupportedException>(() => collection.Remove("a"));
        Assert.Throws<NotSupportedException>(() => collection.RemoveAt(0));
        Assert.Throws<NotSupportedException>(() => collection.Clear());
        Assert.Throws<NotSupportedException>(() => collection.Move(0, 0));
        Assert.Throws<NotSupportedException>(() => collection[0] = "b");
    }

    [Fact]
    public void ReadOnly_Remove_ThrowsEvenWhenItemIsMissing()
    {
        var collection = new ReadOnlyListCollection { Locked = true };

        Assert.Throws<NotSupportedException>(() => collection.Remove("missing"));
    }

    [Fact]
    public void ReadOnly_ReadingMembers_Work()
    {
        var collection = new ReadOnlyListCollection { "a" };

        Assert.Single(collection);
        Assert.Equal("a", collection[0]);
        Assert.Contains("a", collection);
    }

    #region Non-generic interfaces

    [Fact]
    public void NonGenericEnumerator_YieldsAllItems()
    {
        IEnumerable collection = new ListCollection<string> { "a", "b" };

        var items = new List<object?>();
        foreach (var item in collection)
            items.Add(item);

        Assert.Equal(["a", "b"], items);
    }

    [Fact]
    public void NonGenericCollection_IsNotSynchronizedAndSharesSyncRootWithBackingStore()
    {
        var container = new List<string>();
        // ReSharper disable once CollectionNeverQueried.Local
        ICollection collection = new ListCollection<string>(container);

        Assert.False(collection.IsSynchronized);
        Assert.Same(((ICollection)container).SyncRoot, collection.SyncRoot);
    }

    [Fact]
    public void NonGenericList_IsFixedSize_FollowsIsReadOnly()
    {
        var collection = new ReadOnlyListCollection();
        IList list = collection;

        Assert.False(list.IsFixedSize);

        collection.Locked = true;

        Assert.True(list.IsFixedSize);
    }

    [Fact]
    public void NonGenericIndexer_ReadsAndWritesItem()
    {
        IList list = new ListCollection<string> { "a" };

        Assert.Equal("a", list[0]);

        list[0] = "b";

        Assert.Equal("b", list[0]);
    }

    [Fact]
    public void NonGenericIndexOfAndContains_ForeignType_ReportNoMatch()
    {
        IList list = new ListCollection<string> { "a" };

        Assert.Equal(0, list.IndexOf("a"));
        Assert.True(list.Contains("a"));
        Assert.Equal(-1, list.IndexOf(7));
        Assert.False(list.Contains(7));
    }

    [Fact]
    public void GenericCollectionAdd_AppendsAtEnd()
    {
        ICollection<string> collection = new ListCollection<string> { "a" };

        collection.Add("b");

        Assert.Equal(["a", "b"], collection);
    }

    [Fact]
    public void GenericListInsert_PutsItemAtIndex()
    {
        IList<string> list = new ListCollection<string> { "a", "c" };

        list.Insert(1, "b");

        Assert.Equal(["a", "b", "c"], list);
    }

    [Fact]
    public void NonGenericAdd_ReturnsIndexOfAddedItem()
    {
        IList list = new ListCollection<string> { "a" };

        Assert.Equal(1, list.Add("b"));
        Assert.Equal("b", list[1]);
    }

    [Fact]
    public void NonGenericInsert_PutsItemAtIndex()
    {
        IList list = new ListCollection<string> { "a", "c" };

        list.Insert(1, "b");

        Assert.Equal("b", list[1]);
    }

    [Fact]
    public void NonGenericRemove_ForeignType_LeavesCollectionUnchanged()
    {
        var collection = new ListCollection<string> { "a", "b" };
        IList list = collection;

        list.Remove(7);
        Assert.Equal(["a", "b"], collection);

        list.Remove("a");
        Assert.Equal(["b"], collection);
    }

    [Fact]
    public void NonGenericRemoveAt_RemovesItem()
    {
        var collection = new ListCollection<string> { "a", "b" };

        ((IList)collection).RemoveAt(0);

        Assert.Equal(["b"], collection);
    }

    [Fact]
    public void NonGenericClear_RemovesEveryItem()
    {
        var collection = new ListCollection<string> { "a", "b" };

        ((IList)collection).Clear();

        Assert.Empty(collection);
    }

    [Fact]
    public void NonGenericCopyTo_WritesItemsAtOffset()
    {
        ICollection collection = new ListCollection<string> { "a", "b" };
        var target = new string[3];

        collection.CopyTo(target, 1);

        Assert.Equal(new[] { null, "a", "b" }, target);
    }

    #endregion

    private class RecordingListCollection : ListCollection<string>
    {
        public List<string> Events { get; } = [];

        protected override void OnItemInserting(int index, string item) => Events.Add($"inserting:{index}:{item}");
        protected override void OnItemInserted(int index, string item) => Events.Add($"inserted:{index}:{item}");
        protected override void OnItemRemoving(int index, string item) => Events.Add($"removing:{index}:{item}");
        protected override void OnItemRemoved(int index, string item) => Events.Add($"removed:{index}:{item}");
        protected override void OnCollectionChanged() => Events.Add("changed");
    }

    private class ReadOnlyListCollection : ListCollection<string>
    {
        public bool Locked { get; set; }

        public override bool IsReadOnly => Locked;
    }
}
