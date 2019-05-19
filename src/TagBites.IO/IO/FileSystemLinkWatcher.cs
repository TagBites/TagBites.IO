using System;
using TagBites.Utils;

namespace TagBites.IO
{
    public abstract class FileSystemLinkWatcher : IFileSystemLinkWatcher
    {
        public event EventHandler<FileSystemLinkChangeEventArgs> Created;
        public event EventHandler<FileSystemLinkChangeEventArgs> Changed;
        public event EventHandler<FileSystemLinkChangeEventArgs> Deleted;
        public event EventHandler<FileSystemLinkMoveEventArgs> Moved;

        public IFileSystemLink Link { get; }
        protected FileSystem FileSystem => Link.FileSystem;
        protected bool Recursive { get; }

        protected FileSystemLinkWatcher(IFileSystemLink link, bool recursive)
        {
            Link = link ?? throw new ArgumentNullException(nameof(link));
            Recursive = recursive;
        }
        ~FileSystemLinkWatcher()
        {
            Dispose(false);
        }


        protected void OnCreated(string fullName)
        {
            var eh = Created;
            if (eh == null)
                return;

            var link = GetLink(fullName);
            if (link == null)
                return;

            eh(this, new FileSystemLinkChangeEventArgs(link, FileSystemLinkEventType.Create));
        }
        protected void OnChanged(string fullName)
        {
            var eh = Changed;
            if (eh == null)
                return;

            var link = GetLink(fullName);
            if (link == null)
                return;

            eh(this, new FileSystemLinkChangeEventArgs(GetLink(fullName), FileSystemLinkEventType.Change));
        }
        protected void OnDeleted(string fullName)
        {
            var eh = Deleted;
            if (eh == null)
                return;

            var link = GetLink(fullName);
            if (link == null)
                return;

            eh(this, new FileSystemLinkChangeEventArgs(GetLink(fullName, true), FileSystemLinkEventType.Delete));
        }
        protected void OnMoved(string sourceFullName, string destinationFullName)
        {
            var eh = Moved;
            if (eh == null)
                return;

            var source = GetLink(sourceFullName);
            var destination = GetLink(destinationFullName);
            if (source == null && destination == null)
                return;

            eh(this, new FileSystemLinkMoveEventArgs(source ?? GetLink(sourceFullName, filterToLinkRelated: false), destination ?? GetLink(destinationFullName, filterToLinkRelated: false)));
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected virtual void Dispose(bool disposing)
        { }

        private IFileSystemLink GetLink(string fullName, bool forDelete = false, bool filterToLinkRelated = true)
        {
            var correctPath = FileSystem.CorrectPathInternal(fullName);
            if (Link.FullName == correctPath)
                return Link;

            if (filterToLinkRelated)
            {
                if (Link.Type != FileSystemLinkType.Directory)
                    return null;

                var prefix = !Link.FullName.EndsWith("/") ? Link.FullName + "/" : Link.FullName;
                if (!correctPath.StartsWith(prefix))
                    return null;

                if (!Recursive)
                {
                    if (!string.IsNullOrEmpty(PathHelper.GetDirectoryName(correctPath.Remove(0, prefix.Length))))
                        return null;
                }
            }

            FileSystemStructureLink link = null;
            if (!forDelete)
                link = FileSystem.GetExisting(correctPath);

            if (link == null)
            {
                var isDirectory = correctPath.EndsWith("/") || string.IsNullOrEmpty(PathHelper.GetExtension(correctPath));
                link = isDirectory
                    ? (FileSystemStructureLink)FileSystem.GetDirectory(correctPath)
                    : FileSystem.GetFile(correctPath);
            }

            return link;
        }
    }
}
