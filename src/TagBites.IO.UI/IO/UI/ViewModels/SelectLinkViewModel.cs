using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using TagBites.UI.Annotations;

namespace TagBites.IO.UI.ViewModels
{
    enum SelectLinkOperation
    {
        Select,
        Open,
        Save
    }

    [UIWindow(UIWindowType.Dialog)]
    internal class SelectLinkViewModel : INotifyPropertyChanged
    {
        private VirtualFileExplorerNode _root;
        private IList<Item> _items;
        private IList<object> _itemsSelectedRows;
        private Item _itemsFocusedRow;

        public event PropertyChangedEventHandler PropertyChanged;

        [Browsable(false)]
        public SelectLinkOperation Operation { get; set; }
        [Browsable(false)]
        public bool SelectFileMode { get; set; }
        [Browsable(false)]
        public bool SelectManyMode { get; set; }
        [Browsable(false)]
        public VirtualFileExplorerNode Root
        {
            get => _root;
            set
            {
                if (_root != value)
                {
                    _root = value;
                    _items = null;
                    _itemsFocusedRow = null;
                    _itemsSelectedRows = null;
                    OnPropertyChanged(nameof(Items));
                }
            }
        }

        [Browsable(false)]
        public VirtualFileExplorerNode[] SelectedNodes { get; private set; }

        [UIList(ReadOnly = true, Editable = false, ShowMenu = false, SelectMode = UIListSelectMode.OneRecord,
            FocusedRowProperty = nameof(ItemsFocusedRow), SelectedRowsProperty = nameof(ItemsSelectedRowsReal),
            EnterCommand = nameof(Enter))]
        public virtual IList<Item> Items
        {
            get
            {
                if (Root == null)
                    return null;

                if (_items == null)
                {
                    _items = new List<Item>();

                    if (Root.Parent != null)
                        _items.Add(new Item(Root.Parent, "..", true));

                    foreach (var node in Root.Nodes.OrderBy(x => x.Type).ThenBy(x => x.VirtualName))
                        if (node.Type == FileSystemLinkType.Directory || SelectFileMode)
                            _items.Add(new Item(node));
                }

                return _items;
            }
        }
        [Browsable(false)]
        public Item ItemsFocusedRow
        {
            get => _itemsFocusedRow ?? (_itemsFocusedRow = Items.FirstOrDefault());
            set => _itemsFocusedRow = value;
        }
        [Browsable(false)]
        public IList<object> ItemsSelectedRowsReal
        {
            get => _itemsSelectedRows ?? (_itemsSelectedRows = new object[] { Items.FirstOrDefault() });
            set => _itemsSelectedRows = value;
        }
        [Browsable(false)]
        public IEnumerable<Item> ItemsSelectedRows => ItemsSelectedRowsReal?.Cast<Item>();


        [Browsable(false)]
        [UICommand(UICommandBehavior.Ok, StatusMethod = nameof(CanSelect))]
        public void Enter() => SelectCore(true);

        [UICommand(UICommandSection.Navigation, UICommandBehavior.Ok, DisplayNameMethod = nameof(GetSelectText), StatusMethod = nameof(CanSelect))]
        public void Select() => SelectCore(false);
        public string GetSelectText() => Operation.ToString();
        private void SelectCore(bool enter)
        {
            var next = ItemsSelectedRows.FirstOrDefault(x => x.IsPrevious
                                                             || SelectFileMode && x.Node.Type == FileSystemLinkType.Directory
                                                             || !SelectFileMode && enter && x == ItemsFocusedRow);
            if (next != null)
            {
                Root = next.Node;
                throw new OperationCanceledException();
            }

            SelectedNodes = ItemsSelectedRows.Select(x => x.Node).ToArray();
        }
        public bool CanSelect()
        {
            if (ItemsSelectedRows == null || !ItemsSelectedRows.Any() || ItemsFocusedRow == null)
                return false;

            return SelectFileMode || ItemsSelectedRows.Any(x => x.Node.Type == FileSystemLinkType.Directory);
        }

        private void OnPropertyChanged([CallerMemberName]string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public override string ToString()
        {
            if (SelectFileMode)
                return "Select File";

            return "Select Directory";
        }

        public class Item
        {
            public VirtualFileExplorerNode Node { get; }
            public bool IsPrevious { get; }

            [UIListColumn(0)]
            public string Name { get; }
            [UIListColumn(1, SizeMode = UIListColumnSizeMode.Absolute, Size = 60)]
            public string Type => Node.Type == FileSystemLinkType.Directory ? "Folder" : "";

            public Item(VirtualFileExplorerNode node)
            {
                Node = node;
                Name = node.VirtualName;
            }
            public Item(VirtualFileExplorerNode node, string name, bool isPrevious)
            {
                Name = name;
                Node = node;
                IsPrevious = isPrevious;
            }
        }
    }

    class SelectLinksViewModel : SelectLinkViewModel
    {
        [UIList(ReadOnly = true, Editable = false, ShowMenu = false, SelectMode = UIListSelectMode.ManyRecords,
            FocusedRowProperty = nameof(ItemsFocusedRow), SelectedRowsProperty = nameof(ItemsSelectedRowsReal),
            EnterCommand = nameof(Enter))]
        public override IList<Item> Items => base.Items;
    }
}
