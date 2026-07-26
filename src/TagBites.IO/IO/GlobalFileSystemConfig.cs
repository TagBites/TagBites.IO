using System.ComponentModel;

namespace TagBites.IO;

/// <summary>
/// Provides library-wide configuration for TagBites.IO. This is an advanced extensibility
/// point, not meant for typical consumers - hence it is hidden from IntelliSense.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public class GlobalFileSystemConfig
{
    private static Func<Func<Task>, CancellationToken, Task> s_taskFactory = Task.Run;

    /// <summary>
    /// Gets or sets the delegate used to run background work scheduled internally by the
    /// library (e.g. by <see cref="FileSystemLinkSynchronizer"/>). Defaults to <see cref="Task.Run(Func{Task})"/>;
    /// override it to control scheduling (e.g. for deterministic tests or a custom <see cref="TaskScheduler"/>).
    /// </summary>
    public static Func<Func<Task>, CancellationToken, Task> TaskFactory
    {
        get => s_taskFactory;
        set => s_taskFactory = value ?? throw new ArgumentNullException(nameof(value));
    }


    internal static Task Run(Func<Task> action, CancellationToken token = default) => TaskFactory(action, token);
    internal static async Task<TResult> Run<TResult>(Func<Task<TResult>> action, CancellationToken token = default)
    {
        // Unconstrained TResult: the value is always assigned by the awaited action below.
        var result = default(TResult)!;
        await TaskFactory(async () => result = await action().ConfigureAwait(false), token).ConfigureAwait(false);

        return result;
    }
}
