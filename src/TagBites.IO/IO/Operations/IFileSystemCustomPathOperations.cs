namespace TagBites.IO.Operations;

/// <summary>
/// Provides custom path handling for a <see cref="FileSystem"/>.
/// </summary>
[PublicAPI]
public interface IFileSystemCustomPathOperations
{
    /// <summary>
    /// Gets the character that separates directory levels in a path.
    /// </summary>
    /// <returns>A <see cref="char"/> used by the file system to separate directory levels.</returns>
    char DirectorySeparator { get; }


    /// <summary>
    /// Gets a correct path for the specified path.
    /// </summary>
    /// <param name="path">The path to correct.</param>
    /// <returns>A <see cref="string"/> representing the correct path.</returns>
    string CorrectPath(string path);
}
