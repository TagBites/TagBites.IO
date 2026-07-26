using System.ComponentModel;

namespace TagBites.IO;
[EditorBrowsable(EditorBrowsableState.Never)]
public class GlobalFileSystemConfig
{
    private static Func<Func<Task>, CancellationToken, Task> s_taskFactory = Task.Run;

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
