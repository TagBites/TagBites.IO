using TagBites.Utils;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(AsyncLock))]
public class AsyncLockTests
{
    [Fact]
    public void Lock_Released_CanBeTakenAgain()
    {
        var asyncLock = new AsyncLock();

        using (asyncLock.Lock())
        { }

        using (asyncLock.Lock())
        { }
    }

    [Fact]
    public async Task Lock_Held_BlocksSecondCallerUntilReleasedAsync()
    {
        var asyncLock = new AsyncLock();
        var entered = new ManualResetEventSlim();
        var locker = asyncLock.Lock();
        var waiting = Task.Run(() =>
        {
            using (asyncLock.Lock())
                entered.Set();
        });

        Assert.False(entered.Wait(100));

        locker.Dispose();
        await waiting;

        Assert.True(entered.IsSet);
    }

    [Fact]
    public async Task LockAsync_Held_BlocksSecondCallerUntilReleasedAsync()
    {
        var asyncLock = new AsyncLock();

        var locker = await asyncLock.LockAsync();
        var waiting = asyncLock.LockAsync();

        Assert.False(waiting.IsCompleted);

        locker.Dispose();

        (await waiting).Dispose();
    }

    [Fact]
    public async Task LockAsync_ConcurrentCallers_RunOneAtATimeAsync()
    {
        const int callers = 20;
        var asyncLock = new AsyncLock();
        var inside = 0;
        var maxInside = 0;

        await Task.WhenAll(Enumerable.Range(0, callers).Select(async _ =>
        {
            using (await asyncLock.LockAsync())
            {
                maxInside = Math.Max(maxInside, Interlocked.Increment(ref inside));
                await Task.Delay(1);
                Interlocked.Decrement(ref inside);
            }
        }));

        Assert.Equal(1, maxInside);
        Assert.Equal(0, inside);
    }

    [Fact]
    public void Lock_ConcurrentCallers_RunOneAtATime()
    {
        const int callers = 20;
        var asyncLock = new AsyncLock();
        var inside = 0;
        var maxInside = 0;

        Parallel.For(0, callers, _ =>
        {
            using (asyncLock.Lock())
            {
                maxInside = Math.Max(maxInside, Interlocked.Increment(ref inside));
                Thread.Sleep(1);
                Interlocked.Decrement(ref inside);
            }
        });

        Assert.Equal(1, maxInside);
        Assert.Equal(0, inside);
    }

    [Fact]
    public async Task LockAsync_ReleasedOnDifferentThread_DoesNotThrowAsync()
    {
        var asyncLock = new AsyncLock();

        var locker = await Task.Run(async () => await asyncLock.LockAsync());
        await Task.Run(() => locker.Dispose());

        using (asyncLock.Lock())
        { }
    }
}
