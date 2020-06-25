using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TagBites.Collections.ObjectModel;
using TagBites.Utils;

namespace TagBites.IO
{
    public enum VirtualFileExplorerNodeChange
    {
        Property,
        Structure,
        RootReplace
    }

    public class VirtualFileExplorerNodeEventArgs : EventArgs
    {
        public VirtualFileExplorerNode Node { get; }

        public VirtualFileExplorerNodeEventArgs(VirtualFileExplorerNode node)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
        }
    }

    public class VirtualFileExplorerNodeChangedEventArgs : VirtualFileExplorerNodeEventArgs
    {
        public VirtualFileExplorerNodeChange ChangeType { get; }

        internal VirtualFileExplorerNodeChangedEventArgs(VirtualFileExplorerNodeChange changeType, VirtualFileExplorerNode node)
            : base(node)
        {
            ChangeType = changeType;
        }
    }

    public class VirtualFileExplorerNode : VirtualFileExplorerElement
    {
        private string _virtualName;
        private bool _nodeReadOnly;
        private bool _showExtension;
        private int _priority;

        private IList<VirtualFileExplorerNode> m_nodes;
        private bool m_loaded;
        private int _suppressChangesCount;
        private bool _pendingChanges;
        public bool IsVirtual => Link == null;
        public string VirtualFullName => PathHelper.Combine(Parent?.VirtualFullName, VirtualName);
        public string VirtualName
        {
            get => _virtualName ?? Link.Name;
            set
            {
                if (value == null && Link == null || value != null && string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException();

                if (_virtualName != value)
                {
                    _virtualName = value;
                    OnNodeChanged(nameof(VirtualName));
                }
            }
        }
        public string VirtualNameWithoutExtension => Type == FileSystemLinkType.File ? PathHelper.GetFileNameWithoutExtension(VirtualName) : VirtualName;
        public string Extension => Type == FileSystemLinkType.File ? PathHelper.GetExtension(VirtualName) : String.Empty;
        public Exception LoadException { get; private set; }

        public FileSystemStructureLink Link { get; internal set; }
        public FileSystemLinkType Type => Link?.Type ?? FileSystemLinkType.Directory;

        public bool NodeReadOnly
        {
            get => _nodeReadOnly || IsVirtual;
            set
            {
                if (_nodeReadOnly != value)
                {
                    _nodeReadOnly = value;
                    OnNodeChanged(nameof(NodeReadOnly));
                }
            }
        }
        public bool ShowExtension
        {
            get => _showExtension && Type != FileSystemLinkType.Directory;
            set
            {
                if (_showExtension != value)
                {
                    _showExtension = value;
                    OnNodeChanged(nameof(ShowExtension));
                }
            }
        }
        public int Priority
        {
            get => _priority;
            set
            {
                if (_priority != value)
                {
                    _priority = value;
                    OnNodeChanged(nameof(Priority));
                }
            }
        }

        public VirtualFileExplorer Explorer => Parent?.Explorer ?? base.Parent as VirtualFileExplorer;
        public new VirtualFileExplorerNode Parent => base.Parent as VirtualFileExplorerNode;
        public IList<VirtualFileExplorerNode> Nodes
        {
            get
            {
                if (!Loaded && Explorer != null)
                    Reload();

                return m_nodes;
            }
        }
        public bool Loaded => m_loaded || IsVirtual || Type != FileSystemLinkType.Directory;

        public VirtualFileExplorerNode(string virtualName)
        {
            if (string.IsNullOrWhiteSpace(virtualName))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(virtualName));

            _virtualName = virtualName;
            m_nodes = new ChildrenCollection(this);
        }
        public VirtualFileExplorerNode(FileSystemStructureLink link)
        {
            if (link == null)
                throw new ArgumentNullException(nameof(link));

            Link = link;
            m_nodes = new VirtualFileExplorerNode[0];
        }
        public VirtualFileExplorerNode(FileSystemStructureLink link, string virtualName)
            : this(link)
        {
            if (string.IsNullOrWhiteSpace(virtualName))
                throw new ArgumentException("Value cannot be null or whitespace.", nameof(virtualName));

            _virtualName = virtualName;
        }


        public bool ReloadRecursive()
        {
            var changed = false;

            var stack = new Stack<VirtualFileExplorerNode>();
            stack.Push(this);

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                changed |= Reload();

                foreach (var item in node.Nodes)
                    if (item.Loaded && !IsVirtual && Type == FileSystemLinkType.Directory)
                        stack.Push(item);
            }

            return changed;
        }
        public bool Reload()
        {
            if (IsVirtual || Type != FileSystemLinkType.Directory)
                return false;

            var explorer = Explorer;
            if (explorer == null)
                throw new InvalidOperationException("Can not reload node not rooted to explorer.");

            // Load
            IList<FileSystemStructureLink> items;
            try
            {
                LoadException = null;
                items = ((DirectoryLink)Link).GetLinks();
            }
            catch (Exception e)
            {
                items = new List<FileSystemStructureLink>();
                LoadException = e;
            }
            var includedItems = new List<Tuple<VirtualFileExplorerResolveEventArgs, VirtualFileExplorerNode>>();

            foreach (var item in items)
            {
                var e = new VirtualFileExplorerResolveEventArgs(this, item);
                explorer.OnResolve(e);

                if (e.Include)
                    includedItems.Add(Tuple.Create(e, m_nodes.FirstOrDefault(x => Equals(x.Link, e.Link))));
            }

            // Replace
            var children = new List<VirtualFileExplorerNode>();
            var changed = includedItems.Count != m_nodes.Count;
            var listChanged = changed;

            foreach (var item in includedItems.OrderBy(x => x.Item1.VirtualName))
            {
                var e = item.Item1;
                var node = item.Item2;

                if (node == null)
                {
                    node = new VirtualFileExplorerNode(e.Link, e.VirtualName)
                    {
                        ShowExtension = e.ShowExtension,
                        NodeReadOnly = e.NodeReadOnly
                    };
                    SetChild(node, true);

                    changed = true;
                    listChanged = true;
                }
                else
                {
                    node.BeginEdit();
                    node.Link = e.Link;

                    if (e.VirtualName != node.VirtualName)
                    {
                        node.VirtualName = e.VirtualName;
                        changed = true;
                    }
                    if (e.ShowExtension != node.ShowExtension)
                    {
                        node.ShowExtension = e.ShowExtension;
                        changed = true;
                    }
                    if (e.NodeReadOnly != node.NodeReadOnly)
                    {
                        node.NodeReadOnly = e.NodeReadOnly;
                        changed = true;
                    }

                    node.EndEdit();
                }

                children.Add(node);
            }

            if (changed)
            {
                if (listChanged)
                {
                    var notExisting = new HashSet<VirtualFileExplorerNode>(m_nodes);
                    foreach (var child in children)
                        notExisting.Remove(child);

                    foreach (var node in notExisting)
                        SetChild(node, false);

                    m_nodes = children.AsReadOnly();
                    m_loaded = true;

                    OnNodeStructureChanged();
                }
            }

            m_loaded = true;
            return changed;
        }

        public VirtualFileExplorerNode CreateNewFile()
        {
            if (Type != FileSystemLinkType.Directory)
                throw new InvalidOperationException("Can not add file to file.");

            var name = "Dokument";
            var defaultExtension = ".md"; // TODO
            var index = 0;
            var newName = name + defaultExtension;
            while (Nodes.Any(x => x.Link.Name == newName))
                newName = name + " " + ++index + defaultExtension;

            var file = ((DirectoryLink)Link).GetFile(newName);
            file.Write(Stream.Null);

            Reload();
            return Nodes.FirstOrDefault(x => x.Link == file);
        }
        public VirtualFileExplorerNode CreateDirectoryFile()
        {
            if (Type != FileSystemLinkType.Directory)
                throw new InvalidOperationException("Can not add directory to file.");

            var name = "Folder";
            var index = 0;
            var newName = name + " " + ++index;
            while (Nodes.Any(x => x.Link.Name == newName))
                newName = name + " " + ++index;

            var directory = ((DirectoryLink)Link).GetDirectory(newName);
            directory.Create();

            Reload();
            return Nodes.FirstOrDefault(x => x.Link == directory);
        }
        public VirtualFileExplorerNode MoveTo(VirtualFileExplorerNode destination)
        {
            if (destination.IsVirtual)
                throw new InvalidOperationException();
            if (destination.Type != FileSystemLinkType.Directory)
                throw new InvalidOperationException("Can not move file/directory to file.");

            FileSystemStructureLink newLink;

            try
            {
                newLink = Link.MoveTo((DirectoryLink)destination.Link);
            }
            finally
            {
                Parent?.Reload();
                destination.Reload();
            }

            return destination.Nodes.FirstOrDefault(x => x.Link == newLink);
        }
        public void Rename(string newVirtualName)
        {
            if (NodeReadOnly)
                throw new InvalidOperationException();

            var newLink = Link.Rename(newVirtualName);

            BeginEdit();
            VirtualName = newLink.Name;
            Link = newLink;
            EndEdit();
        }
        public void Delete()
        {
            if (NodeReadOnly)
                throw new InvalidOperationException();

            try
            {
                Link.Delete();
            }
            finally
            {
                Parent?.Reload();
            }
        }

        private void BeginEdit()
        {
            ++_suppressChangesCount;
        }
        private void EndEdit()
        {
            --_suppressChangesCount;

            if (_suppressChangesCount == 0 && _pendingChanges)
            {
                _pendingChanges = false;
                OnNodeChanged(null);
            }
        }

        private void OnNodeChanged(string propertyName)
        {
            if (_suppressChangesCount == 0)
                Explorer?.OnNodeChanged(this);
            else
                _pendingChanges = true;
        }
        private void OnNodeStructureChanged() => Explorer?.OnNodeStructureChanged(this);

        public override string ToString() => VirtualFullName;

        private class ChildrenCollection : ListCollection<VirtualFileExplorerNode>
        {
            private VirtualFileExplorerNode Owner { get; }

            public ChildrenCollection(VirtualFileExplorerNode owner)
            {
                Owner = owner;
            }


            protected override void OnItemInserting(int index, VirtualFileExplorerNode item)
            {
                Owner.SetChild(item, true);
                base.OnItemInserting(index, item);
            }
            protected override void OnItemRemoved(int index, VirtualFileExplorerNode item)
            {
                Owner.SetChild(item, false);
                base.OnItemRemoved(index, item);
            }
            protected override void OnCollectionChanged()
            {
                Owner.OnNodeStructureChanged();
            }
        }
    }
}
