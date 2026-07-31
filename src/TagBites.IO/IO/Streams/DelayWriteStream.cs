using Path = System.IO.Path;

namespace TagBites.IO.Streams;

internal class DelayWriteStream : ProxyStream
{
    private object? _onClosing;
    private Action? _onDisposed;
    private bool _readonly;

    public override bool CanWrite => !_readonly && base.CanWrite;

    public DelayWriteStream(Action<Stream> onClosing)
        : this(new MemoryStream(), onClosing)
    { }
    public DelayWriteStream(Stream stream, Action<Stream>? onClosing, Action? onDisposed = null)
        : base(stream)
    {
        _onClosing = onClosing;
        _onDisposed = onDisposed;
    }
    public DelayWriteStream(Stream stream, Func<Stream, Task>? onClosing, Action? onDisposed = null)
        : base(stream)
    {
        _onClosing = onClosing;
        _onDisposed = onDisposed;
    }


    public void SetReadonly() => _readonly = true;

#if NETSTANDARD2_1_OR_GREATER || NET5_0_OR_GREATER
    public override async ValueTask DisposeAsync()
    {
        try
        {
            if (_onClosing is Func<Stream, Task> closing)
            {
                _onClosing = null;

                await Stream.FlushAsync().ConfigureAwait(false);
                Stream.Seek(0, SeekOrigin.Begin);

                await closing(Stream).ConfigureAwait(false);
            }
        }
        finally
        {
            Close();
        }
    }
#endif
    public override void Close()
    {
        try
        {
            if (_onClosing is { } closing)
            {
                _onClosing = null;

                Stream.Flush();
                Stream.Seek(0, SeekOrigin.Begin);

                switch (closing)
                {
                    case Action<Stream> a:
                        a(Stream);
                        break;

                    case Func<Stream, Task> f:
                        f(Stream).GetAwaiter().GetResult();
                        break;
                }
            }
        }
        finally
        {
            base.Close();

            if (_onDisposed is { } disposed)
            {
                _onDisposed = null;

                disposed();
            }
        }
    }

    public static DelayWriteStream CreateUsingTempFile(Action<Stream>? init, Action<Stream>? onClosing = null)
    {
        var tmp = Path.GetTempFileName();
        var tmpStream = File.Create(tmp);

        try
        {
            init?.Invoke(tmpStream);

            tmpStream.Seek(0, SeekOrigin.Begin);
        }
        catch
        {
            try
            {
                tmpStream.Dispose();
            }
            catch
            {
                // ignored
            }

            try
            {
                File.Delete(tmp);
            }
            catch
            {
                // ignored
            }

            throw;
        }

        return new DelayWriteStream(
            tmpStream,
            onClosing,
            () => File.Delete(tmp));
    }
    public static async Task<DelayWriteStream> CreateUsingTempFileAsync(Func<Stream, Task>? init, Func<Stream, Task>? onClosing = null)
    {
        var tmp = Path.GetTempFileName();
        var tmpStream = File.Create(tmp);

        try
        {
            var task = init?.Invoke(tmpStream);
            if (task != null)
                await task.ConfigureAwait(false);

            tmpStream.Seek(0, SeekOrigin.Begin);
        }
        catch
        {
            try
            {
                tmpStream.Dispose();
            }
            catch
            {
                // ignored
            }

            try
            {
                File.Delete(tmp);
            }
            catch
            {
                // ignored
            }

            throw;
        }

        return new DelayWriteStream(
            tmpStream,
            onClosing,
            () => File.Delete(tmp));
    }
}
