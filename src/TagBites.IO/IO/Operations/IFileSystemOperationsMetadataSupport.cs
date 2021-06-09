namespace TagBites.IO.Operations
{
    public interface IFileSystemOperationsMetadataSupport
    {
        public bool IsHiddenSupport { get; }
        public bool IsReadOnly { get; }
        public bool LastWriteTime { get; }
    }
}
