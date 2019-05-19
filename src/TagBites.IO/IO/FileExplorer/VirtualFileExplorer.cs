using System;

namespace TagBites.IO
{
    public class VirtualFileExplorerResolveEventArgs : FileSystemLinkEventArgs
    {
        private string _virtualName;
        private bool _showExtension = true;

        public VirtualFileExplorerNode Parent { get; }
        public new FileSystemStructureLink Link => (FileSystemStructureLink)base.Link;

        public bool Include { get; set; }
        public string VirtualName
        {
            get => _virtualName ?? Link.Name;
            set
            {
                if (value == null && Link == null || value != null && string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException();

                _virtualName = value;
            }
        }

        public bool NodeReadOnly { get; set; }
        public bool ShowExtension
        {
            get => _showExtension && Link.Type != FileSystemLinkType.Directory;
            set => _showExtension = value;
        }

        internal VirtualFileExplorerResolveEventArgs(VirtualFileExplorerNode parent, IFileSystemLink link)
            : base(link)
        {
            Parent = parent ?? throw new ArgumentNullException(nameof(parent));
            ShowExtension = link.Type == FileSystemLinkType.File;
            Include = true;
        }
    }

    public class VirtualFileExplorer : VirtualFileExplorerElement
    {
        public event EventHandler<VirtualFileExplorerResolveEventArgs> Resolving;
        public event EventHandler<VirtualFileExplorerNodeChangedEventArgs> NodeChanged;

        private VirtualFileExplorerNode _root;
        public VirtualFileExplorerNode Root
        {
            get => _root;
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));

                if (_root != value)
                {
                    if (_root != null)
                        SetChild(_root, false);

                    _root = value;
                    SetChild(value, true);

                    OnRootChanged(_root);
                }
            }
        }
        public bool ShowRoot { get; set; } = false;

        public VirtualFileExplorer()
        {
            Root = new VirtualFileExplorerNode("Root");
        }


        internal void OnResolve(VirtualFileExplorerResolveEventArgs e) => Resolving?.Invoke(this, e);
        private void OnRootChanged(VirtualFileExplorerNode node) => NodeChanged?.Invoke(this, new VirtualFileExplorerNodeChangedEventArgs(VirtualFileExplorerNodeChange.RootReplace, node));
        internal void OnNodeChanged(VirtualFileExplorerNode node) => NodeChanged?.Invoke(this, new VirtualFileExplorerNodeChangedEventArgs(VirtualFileExplorerNodeChange.Property, node));
        internal void OnNodeStructureChanged(VirtualFileExplorerNode node) => NodeChanged?.Invoke(this, new VirtualFileExplorerNodeChangedEventArgs(VirtualFileExplorerNodeChange.Structure, node));

        public override string ToString() => Root?.ToString() ?? "[No root]";
    }
}
