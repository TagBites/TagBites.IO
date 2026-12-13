namespace TagBites.IO;

/// <summary>
/// Specifies the file system exception resolve mode.
/// </summary>
[PublicAPI]
public enum FileSystemExceptionResolveMode
{
    /// <summary>
    /// Leaves the failed item unprocessed and continues with the next one.
    /// </summary>
    Skip,
    /// <summary>
    /// Attempts the failed operation again.
    /// </summary>
    Retry,
    /// <summary>
    /// Stops the operation and rethrows the exception to the caller.
    /// </summary>
    Error
}
