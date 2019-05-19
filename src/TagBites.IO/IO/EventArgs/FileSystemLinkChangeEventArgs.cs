namespace TagBites.IO
{
    public class FileSystemLinkChangeEventArgs : FileSystemLinkEventArgs
    {
        public FileSystemLinkEventType EventType { get; }

        public FileSystemLinkChangeEventArgs(IFileSystemLink link, FileSystemLinkEventType eventType)
            : base(link)
        {
            EventType = eventType;
        }
    }
}
