using System.ComponentModel;
#pragma warning disable CS1591

namespace TagBites.Utils;

[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
internal class AsyncLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);


    [MustUseReturnValue]
    public Locker Lock()
    {
        _semaphore.Wait();
        return new Locker(this);
    }

    [MustUseReturnValue]
    public async Task<Locker> LockAsync()
    {
        await _semaphore.WaitAsync().ConfigureAwait(false);
        return new Locker(this);
    }

    public readonly struct Locker : IDisposable
    {
        private readonly AsyncLock _owner;

        internal Locker(AsyncLock owner) => _owner = owner;


        public void Dispose() => _owner._semaphore.Release();
    }
}
