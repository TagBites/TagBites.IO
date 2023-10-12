namespace TagBites.IO.Operations;

/// <summary>
/// Provides basic operations for <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemCustomPathOperations
{
    /// <summary>
    /// 
    /// </summary>
    char DirectorySeparator { get; }


    /// <summary>
    /// Gets a correct path for specified path.
    /// </summary>
    /// <param name="path">The path to correct.</param>
    /// <returns>A <see cref="string"/> representing the correct path.</returns>
    string CorrectPath(string path);
}
