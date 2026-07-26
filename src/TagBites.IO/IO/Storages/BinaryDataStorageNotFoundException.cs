namespace TagBites.IO.Storages;

/// <summary>
/// The exception that is thrown when an storage related to content path is not found;
/// </summary>
public class BinaryDataStorageNotFoundException : IOException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="T:BinaryDataStorageNotFoundException" /> class with its message string set to <paramref name="message" />.
    /// </summary>
    /// <param name="message">A <see cref="T:System.String" /> that describes the error.</param>
    internal BinaryDataStorageNotFoundException(string message)
        : base(message)
    { }
}
