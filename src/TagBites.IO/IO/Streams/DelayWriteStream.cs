namespace TagBites.IO.Streams;

internal class DelayWriteStream : ProxyStream
{
    private Action<Stream>? _onDisposed;

    public DelayWriteStream(Action<Stream> onDisposed)
        : this(new MemoryStream(), onDisposed)
    { }
    public DelayWriteStream(Stream stream, Action<Stream>? onDisposed)
        : base(stream)
    {
        _onDisposed = onDisposed;
    }


    public override void Close()
    {
        if (_onDisposed != null)
        {
            _stream.Flush();
            _stream.Seek(0, SeekOrigin.Begin);

            _onDisposed(_stream);
            _onDisposed = null;
        }

        base.Close();
    }
}
