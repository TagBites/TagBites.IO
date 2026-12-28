namespace TagBites.IO;

/// <summary>
/// Provides data for the <see cref="E:TagBites.IO.FileSystemLinkSynchronizer.SyncFailed"/> event.
/// </summary>
[PublicAPI]
public class FileSystemLinkSyncFailedEventArgs : EventArgs
{
    /// <summary>
    /// Gets the source link of the pair that failed to synchronize.
    /// </summary>
    public FileSystemStructureLink Source { get; }
    /// <summary>
    /// Gets the destination link of the pair that failed to synchronize.
    /// </summary>
    public FileSystemStructureLink Destination { get; }
    /// <summary>
    /// Gets the error that ended the attempt.
    /// </summary>
    public Exception Exception { get; }
    /// <summary>
    /// Gets the number of attempts made so far, starting at one.
    /// </summary>
    public int Attempt { get; }
    /// <summary>
    /// Gets a value indicating whether the pair is queued for another attempt.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, the pair is abandoned until its source changes or a caller starts a new synchronization.
    /// </remarks>
    public bool WillRetry { get; }

    internal FileSystemLinkSyncFailedEventArgs(FileSystemStructureLink source, FileSystemStructureLink destination, Exception exception, int attempt, bool willRetry)
    {
        Source = source;
        Destination = destination;
        Exception = exception;
        Attempt = attempt;
        WillRetry = willRetry;
    }
}
