using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.XtraTreeList;
using DevExpress.XtraTreeList.Nodes;
using TagBites.IO.UI.Resources;
using TagBites.UI;
using TagBites.UI.Annotations;
using TagBites.UI.Components;
using TagBites.UI.Components.Styles;
using TagBites.UI.Controls.Lists;
using TagBites.UI.DevForms.Controls.Lists;
using TagBites.UI.WinForms.Controls.Panels;
using TagBites.Utils;

namespace TagBites.IO.UI
{
    public class FileExplorerControl : FrameControl
    {
        public event EventHandler DirectoryLoaded;
        public event EventHandler<VirtualFileExplorerNodeEventArgs> SelectedLinkChanged;
        public event EventHandler<VirtualFileExplorerNodeEventArgs> FileOpen;
        public event EventHandler<VirtualFileExplorerNodeEventArgs> FileEdit;
        public event EventHandler<TreeNodeMenuResolveEventArgs> ItemMenuResolve;

        private readonly DvTreeControl m_tree;
        private TreeNodeModel m_root;
        private VirtualFileExplorer _explorer;

        public VirtualFileExplorer Explorer
        {
            get => _explorer;
            set
            {
                if (_explorer != value)
                {
                    if (_explorer != null)
                        DetachExplorer();

                    _explorer = value;

                    if (_explorer != null)
                        AttachExplorer();
                }
            }
        }

        private TreeNodeModel SelectedTreeNode
        {
            get => m_tree.FocusedItem as TreeNodeModel;
            set
            {
                if (value != null)
                    m_tree.FocusedItem = value;
            }
        }
        public VirtualFileExplorerNode SelectedNode
        {
            get => SelectedTreeNode?.Node;
            set
            {
                if (value != null && SelectedNode?.Link != value.Link)
                    SelectedTreeNode = CollectionHelper.Recursive(m_root, x => x.Children).FirstOrDefault(x => x.Node == value);
            }
        }
        public FileSystemStructureLink SelectedLink
        {
            get => SelectedTreeNode?.Link;
            set
            {
                if (value != null && SelectedLink != value)
                    SelectedTreeNode = CollectionHelper.Recursive(m_root, x => x.Children).FirstOrDefault(x => x.Link == value);
            }
        }

        public FileExplorerControl()
        {
            // Tree
            {
                m_tree = (DvTreeControl)UIPlatform.Current.ControlFactory.CreateTreeListControl();
                ((ITreeListControl)m_tree).Columns.Add(new ListColumn() { FieldName = nameof(TreeNodeModel.Type) });
                ((ITreeListControl)m_tree).Columns.Add(new ListColumn() { FieldName = nameof(TreeNodeModel.Priority) });
                ((ITreeListControl)m_tree).Columns.Add(new ListColumn() { FieldName = nameof(TreeNodeModel.DisplayName), VisibleIndex = 1, AutoSize = true });
                m_tree.Columns[0].Visible = false;
                m_tree.Columns[1].Visible = false;
                m_tree.Columns[0].SortIndex = 0;
                m_tree.Columns[1].SortIndex = 1;
                m_tree.Columns[2].SortIndex = 2;

                // Data Source
                ((ITreeListControl)m_tree).ParentFieldName = nameof(TreeNodeModel.Parent);
                ((ITreeListControl)m_tree).ChildNodesFieldName = nameof(TreeNodeModel.Children);

                // Edit
                m_tree.HiddenEditor += (s, e) => m_tree.AllowEditItems = false;
                m_tree.AllowEditCollection = false;

                // View 
                var fontName = "sans-serif";
                var font = new Font(fontName, 10.5f);
                m_tree.Appearance.Row.Font = font.Name == fontName ? font : new Font("Segoe UI", 10f);
                m_tree.Appearance.FocusedCell.ForeColor = Color.DodgerBlue;

                var element = GridSkins.GetSkin(m_tree.LookAndFeel)[GridSkins.SkinGridGroupPanel];
                if (element != null)
                    element.Properties[GridSkins.OptFindPanelBorder] = System.Drawing.Color.Empty;

                m_tree.ShowBorder = false;
                m_tree.ColumnHeadersVisible = false;
                m_tree.OptionsView.ShowColumns = false;
                m_tree.OptionsView.ShowIndicator = false;
                m_tree.OptionsView.ShowHorzLines = false;
                m_tree.OptionsView.ShowVertLines = false;
                m_tree.OptionsFind.AllowFindPanel = true;
                m_tree.OptionsFind.AlwaysVisible = true;
                m_tree.OptionsFind.ShowFindButton = false;
                m_tree.OptionsFind.FindNullPrompt = Names.Find + " ...";
                m_tree.TreeLineStyle = LineStyle.None;

                m_tree.FocusedItemChanged += Tree_FocusedRowChanged;
                m_tree.MouseDoubleClick += Tree_MouseDoubleClick;
                m_tree.MouseDown += Tree_MouseDown;
                m_tree.KeyDown += Tree_KeyDown;

                m_tree.Dock = DockStyle.Fill;
                Controls.Add(m_tree);
            }
        }


        public void SelectNode(string virtualFullName)
        {
            var parts = PathHelper.SplitPath(virtualFullName);
            if (parts.Length == 0)
                return;

            var found = m_root?.Node.VirtualName == parts[0];
            var item = found ? m_root : null;

            m_tree.BeginUpdate();
            try
            {
                for (var i = 1; i < parts.Length && item != null && found; i++)
                {
                    found = false;

                    foreach (var child in item.Children)
                    {
                        if (child.Node.VirtualName == parts[i])
                        {
                            var node = m_tree.FindNode(x => m_tree.GetDataRecordByNode(x) == child);
                            if (node != null && !node.Expanded)
                            {
                                node.Expanded = true;
                                node.Expanded = false;
                            }

                            item = child;
                            found = true;
                            break;
                        }
                    }
                }

                if (found)
                    SelectedTreeNode = item;
            }
            finally
            {
                m_tree.EndUpdate();
            }
        }

        protected override void OnHandleCreated(System.EventArgs e)
        {
            base.OnHandleCreated(e);
            AttachExplorer();
        }
        protected override void OnHandleDestroyed(System.EventArgs e)
        {
            base.OnHandleDestroyed(e);
            DetachExplorer();
        }
        protected override void OnBackColorChanged(System.EventArgs e)
        {
            base.OnBackColorChanged(e);
            m_tree.Appearance.Empty.BackColor = BackColor;

            var findControl = m_tree.Controls.OfType<FindPanel>().FirstOrDefault();
            if (findControl != null)
                findControl.BackColor = BackColor;
        }

        private void Explorer_StructureChanged(object sender, FileSystemLinkChangeEventArgs e)
        {
            //if (IsHandleCreated)
            //{
            //    if (Interlocked.CompareExchange(ref m_itemsLoadingPending, 0, 1) == 0)
            //    {
            //        this.BeginInvoke((Action)(() =>
            //        {
            //            if (m_linkToSelect == null
            //                && Tree.FocusedRow is DirectoryLinkExplorerItem node
            //                && e is FileSystemLinkMoveEventArgs em
            //                && em.Destination is FileSystemStructureLink
            //                && node.Link == (em.Link as FileSystemStructureLink))
            //            {
            //                m_linkToSelect = Tuple.Create(node, (FileSystemStructureLink)em.Destination, false);
            //            }

            //            AttachExplorer();
            //        }));
            //    }
            //}
        }

        private void AttachExplorer()
        {
            if (_explorer != null)
            {
                //_explorer.WatcherEnabled = true;
                //_explorer.StructureChanged += Explorer_StructureChanged;
            }

            if (!IsHandleCreated)
                return;

            var rootNode = Explorer.Root;
            if (rootNode == null)
            {
                m_root = null;
                m_tree.DataSource = null;
                m_tree.OptionsView.ShowIndicator = false;
                return;
            }

            rootNode.Reload();

            if (m_root == null)
                m_root = new TreeNodeModel(this, Explorer.Root);
            else
                m_root.Update(Explorer.Root);

            var newDataSource = Explorer.ShowRoot ? (object)m_root : m_root.Children;
            var isNewDataSource = newDataSource != m_tree.DataSource;
            m_tree.DataSource = newDataSource;

            if (!isNewDataSource)
                RefreshDataSource();

            m_tree.OptionsView.ShowIndicator = false;
            m_tree.ExpandToLevel(Explorer.ShowRoot ? 1 : 0);

            DirectoryLoaded?.Invoke(this, EventArgs.Empty);
        }
        private void DetachExplorer()
        {
            if (_explorer != null)
            {
                m_root = null;
                m_tree.DataSource = null;

                try
                {
                    //if (OwnExplorer)
                    //    _explorer.Dispose();
                    //else
                    //    _explorer.StructureChanged -= Explorer_StructureChanged;
                }
                finally
                {
                    _explorer = null;
                }
            }
        }
        public void RefreshDataSource()
        {
            m_tree.RefreshDataSource();
        }

        private void Tree_FocusedRowChanged(object sender, System.EventArgs e)
        {
            OnFocusChanged();
        }
        private void OnFocusChanged(TreeNodeModel source = null)
        {
            var item = m_tree.FocusedItem as TreeNodeModel;
            if (item != null)
                SelectedLinkChanged?.Invoke(this, new VirtualFileExplorerNodeEventArgs(item.Node));
        }

        private void Tree_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            var hitInfo = (sender as TreeList)?.CalcHitInfo(e.Location);
            if (hitInfo == null)
                return;

            var node = hitInfo.HitInfoType == HitInfoType.Cell
                ? m_tree.GetDataRecordByNode(hitInfo.Node) as TreeNodeModel
                : null;
            if (node == null || node.Node.Type == FileSystemLinkType.Directory)
                return;

            FileOpen?.Invoke(this, new VirtualFileExplorerNodeEventArgs(node.Node));
        }
        private void Tree_MouseDown(object sender, MouseEventArgs e)
        {
            var hitInfo = (sender as TreeList)?.CalcHitInfo(e.Location);
            if (hitInfo == null || e.Button != MouseButtons.Right)
                return;

            var node = hitInfo.HitInfoType == HitInfoType.Cell
                ? m_tree.GetDataRecordByNode(hitInfo.Node) as TreeNodeModel
                : null;
            if (node == null)
                return;

            m_tree.FocusedNode = hitInfo.Node;
            try
            {
                var link = node.Link;
                var cmd = new ContextMenuStrip();

                if (link != null)
                {
                    if (link.Type == FileSystemLinkType.File)
                    {
                        //if (FileOpen != null && link.CanRead)
                        //    cmd.Items.Add(Names.Open, null, (s, e2) => OnOpen(node, false));

                        //if (FileEdit != null && link.CanWrite)
                        //    cmd.Items.Add(Names.Edit, null, (s, e2) => OnOpen(node, true));
                    }
                    else if (link.CanWrite && !node.Node.IsVirtual)
                    {
                        cmd.Items.Add(Names.AddFile, null, (s, e2) => OnAdd(node, true));
                        cmd.Items.Add(Names.AddFolder, null, (s, e2) => OnAdd(node, false));
                    }

                    //if (cmd.Items.Count > 0)
                    //    cmd.Items.Add(new ToolStripSeparator());

                    //cmd.Items.Add(Names.Copy, null, (s, e2) => OnCopy(node));

                    if (!node.Node.NodeReadOnly)
                    {
                        if (cmd.Items.Count > 0)
                            cmd.Items.Add(new ToolStripSeparator());

                        if (link.Parent.CanWrite && link.CanWrite)
                            cmd.Items.Add(Names.Remove, null, (s, e2) => OnRemove(node));

                        if (link.Parent.CanWrite && link.CanWrite)
                            cmd.Items.Add(Names.ChangeName, null, (s, e2) => OnRename(hitInfo.Node));
                    }
                }

                if (cmd.Items.Count > 0)
                    cmd.Items.Add(new ToolStripSeparator());
                cmd.Items.Add(Names.Refresh, null, (s, e2) => OnRefresh());

                var exception = node.Node.LoadException;
                if (exception != null)
                {
                    cmd.Items.Add(new ToolStripSeparator());
                    cmd.Items.Add(Names.ShowException, null, (s, e2) => UIManager.ShowExceptionAsync(this, exception));
                }

                ItemMenuResolve?.Invoke(this, new TreeNodeMenuResolveEventArgs(cmd, node.Node));
                cmd.Show(m_tree, hitInfo.Bounds.Left, hitInfo.Bounds.Bottom);
            }
            catch (Exception ex)
            {
                UIManager.ShowExceptionAsync(this, ex);
            }
        }
        private void Tree_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Modifiers == Keys.None && e.KeyData == Keys.F2)
            {
                if (m_tree.FocusedNode != null)
                {
                    OnRename(m_tree.FocusedNode, true);
                    e.Handled = true;
                }
            }
            else if (e.Modifiers == Keys.None && e.KeyData == Keys.Delete)
            {
                if (SelectedTreeNode != null)
                {
                    OnRemove(SelectedTreeNode, true);
                    e.Handled = true;
                }
            }
        }

        private void OnRefresh()
        {
            m_root?.ReloadRecursive(true);
            RefreshDataSource();
        }
        private void OnOpen(TreeNodeModel node, bool forEdit)
        {
            if (node.Type != FileSystemLinkType.File)
                return;

            try
            {
                if (forEdit)
                    FileEdit?.Invoke(this, new VirtualFileExplorerNodeEventArgs(node.Node));
                else
                    FileOpen?.Invoke(this, new VirtualFileExplorerNodeEventArgs(node.Node));
            }
            catch (Exception e)
            {
                UIManager.ShowExceptionAsync(this, e);
            }
        }
        private void OnCopy(TreeNodeModel node)
        {

        }
        private void OnAdd(TreeNodeModel node, bool file)
        {
            var newLink = !file
                ? node.Node.CreateDirectoryFile()
                : node.Node.CreateNewFile();

            node.Reload();
            RefreshDataSource();

            SelectedNode = newLink;
        }
        private void OnRename(TreeListNode node, bool check = false)
        {
            if (check)
            {
                if (m_tree.GetDataRecordByNode(node) is TreeNodeModel ni)
                {
                    if (ni.Node.NodeReadOnly)
                        return;

                    if (ni.Link?.Parent.CanWrite == false)
                        return;
                }
            }

            m_tree.AllowEditItems = true;
            m_tree.FocusedNode = node;
            m_tree.FocusedColumn = m_tree.Columns[nameof(TreeNodeModel.DisplayName)];

            if (m_tree.CanShowEditor)
                m_tree.ShowEditor();
            else
                m_tree.AllowEditItems = false;
        }
        private bool OnMove(TreeNodeModel arrangingItem, TreeNodeModel destination)
        {
            try
            {
                VirtualFileExplorerNode newItem;

                try
                {
                    newItem = arrangingItem.Node.MoveTo(destination.Node);
                }
                finally
                {
                    arrangingItem.Parent?.Reload();
                    destination.Reload();
                    RefreshDataSource();
                }

                SelectedNode = newItem;
                return true;
            }
            catch (Exception e)
            {
                UIManager.ShowExceptionAsync(this, e);
                return false;
            }
        }
        private void OnRemove(TreeNodeModel node, bool check = false)
        {
            if (check)
            {
                if (node.Node.NodeReadOnly)
                    return;

                if (!node.Link.CanWrite)
                    return;
            }

            var result = MessageBox.Show(TagBites.Utils.StringExtensions.ErrorSafeFormat(Names.FileSystemDeleteQuestion0, node.DisplayName), null, MessageBoxButtons.YesNo);
            if (result != DialogResult.Yes)
                return;

            try
            {
                try
                {
                    node.Node.Delete();
                }
                finally
                {
                    node.Parent.Reload();
                    RefreshDataSource();
                }
            }
            catch (Exception e)
            {
                UIManager.ShowExceptionAsync(this, e);
            }
        }

        protected override void Dispose(bool disposing)
        {
            DetachExplorer();
            base.Dispose(disposing);
        }

        public class TreeNodeModel : INotifyPropertyChanged, IGridCellObjectStyleProvider, INodeArrangeSupport
        {
            public event PropertyChangedEventHandler PropertyChanged;

            private readonly IList<TreeNodeModel> m_children = new List<TreeNodeModel>();

            private FileExplorerControl Owner { get; }
            public VirtualFileExplorerNode Node { get; private set; }
            public FileSystemStructureLink Link => Node.Link;

            public TreeNodeModel Parent { get; set; }
            public IList<TreeNodeModel> Children
            {
                get
                {
                    if (!Loaded)
                        Reload();

                    return m_children;
                }
            }

            public bool Loaded { get; private set; }
            public bool ReadOnly => Node.NodeReadOnly;

            [UIListColumn(0, Hidden = true)]
            public FileSystemLinkType Type => Node.Type;
            [UIListColumn(1, Hidden = true)]
            public int Priority => Node.Priority == 0 ? Int32.MaxValue : Node.Priority;
            [UIListColumn(2)]
            public string DisplayName
            {
                get
                {
                    var name = !Node.ShowExtension && Node.Type != FileSystemLinkType.Directory ? Node.VirtualNameWithoutExtension : Node.VirtualName;
                    if (Node.Type == FileSystemLinkType.Directory && Node.LoadException != null)
                        name += " (error!)";
                    return name;
                }
                set
                {
                    if (DisplayName != value)
                    {
                        if (!Node.ShowExtension && Node.Type != FileSystemLinkType.Directory)
                            value += Node.Extension;

                        Node.Rename(value);
                        OnPropertyChanged(nameof(DisplayName));
                    }
                }
            }

            public TreeNodeModel(FileExplorerControl owner, VirtualFileExplorerNode item)
            {
                Owner = owner ?? throw new ArgumentNullException(nameof(owner));
                Node = item ?? throw new ArgumentNullException(nameof(item));
            }


            public void ReloadRecursive(bool withSource = false)
            {
                var stack = new Stack<TreeNodeModel>();
                stack.Push(this);

                while (stack.Count > 0)
                {
                    var model = stack.Pop();
                    model.Reload(withSource);

                    foreach (var child in model.m_children)
                        if (child.Type == FileSystemLinkType.Directory && child.Loaded)
                            stack.Push(child);
                }
            }
            public void Reload(bool withSource = false)
            {
                var node = Node;
                if (withSource)
                    node.Reload();

                var nodes = node.Nodes.Select(x => Tuple.Create(x, m_children.FirstOrDefault(y => x.Link != null ? y.Link == x.Link : x.VirtualFullName == y.Node.VirtualFullName))).ToList();
                var children = new List<TreeNodeModel>();

                foreach (var ni in nodes)
                {
                    var cn = ni.Item1;
                    var cm = ni.Item2;

                    if (cm == null)
                        cm = new TreeNodeModel(Owner, cn) { Parent = this };
                    else
                        cm.Update(cn);

                    children.Add(cm);
                }

                m_children.Clear();

                foreach (var item in children)
                    m_children.Add(item);

                Loaded = true;
            }

            internal void Update(VirtualFileExplorerNode item)
            {
                Node = item ?? throw new ArgumentNullException(nameof(item));
                //OnPropertyChanged("");
            }
            protected virtual void OnPropertyChanged(string propertyName = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }

            bool INodeArrangeSupport.CanArrange(ListArrangeOperation operation, object item) => ArrangeCore(operation, item, true);
            bool INodeArrangeSupport.Arrange(ListArrangeOperation operation, object item) => ArrangeCore(operation, item, false);
            private bool ArrangeCore(ListArrangeOperation operation, object item, bool checkOnly)
            {
                var arrangingItem = this;

                if (operation != ListArrangeOperation.MoveAsChild || arrangingItem == item || arrangingItem.ReadOnly)
                    return false;

                if (!(item is TreeNodeModel target) || target.Type != FileSystemLinkType.Directory)
                    return false;

                if (arrangingItem.Link.IsParentOf(target.Link))
                    return false;

                if (checkOnly)
                    return true;

                return Owner.OnMove(arrangingItem, target);
            }

            public IGridCellStyle GetCellStyle(string propertyName)
            {
                if (propertyName == nameof(DisplayName) && Type == FileSystemLinkType.Directory)
                    return new GridCellStyle() { Font = UIFont.Bold };
                return null;
            }

            public override string ToString() => Node.VirtualFullName;
        }
        public class TreeNodeMenuResolveEventArgs : System.EventArgs
        {
            public ContextMenuStrip Menu { get; }
            public VirtualFileExplorerNode Item { get; }

            public TreeNodeMenuResolveEventArgs(ContextMenuStrip cmd, VirtualFileExplorerNode item)
            {
                Menu = cmd ?? throw new ArgumentNullException(nameof(cmd));
                Item = item ?? throw new ArgumentNullException(nameof(item));
            }
        }
    }
}
