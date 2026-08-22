#pragma warning disable CS1591
using System.ComponentModel;

namespace TagBites.IO.Streams;

[EditorBrowsable(EditorBrowsableState.Never)]
[PublicAPI]
internal class ProxyStream : Stream
{
    private readonly Stream _stream;

    // ReSharper disable once ConvertToAutoPropertyWhenPossible
    protected Stream Stream => _stream;

    public override bool CanRead => _stream.CanRead;
    public override bool CanSeek => _stream.CanSeek;
    public override bool CanWrite => _stream.CanWrite;
    public override long Length => _stream.Length;
    public override long Position { get => _stream.Position; set => _stream.Position = value; }

    public override bool CanTimeout => _stream.CanTimeout;
    public override int ReadTimeout { get => _stream.ReadTimeout; set => _stream.ReadTimeout = value; }
    public override int WriteTimeout { get => _stream.WriteTimeout; set => _stream.WriteTimeout = value; }

    protected ProxyStream(Stream stream) => _stream = stream ?? throw new ArgumentNullException(nameof(stream));


    public override int Read(byte[] buffer, int offset, int count) => _stream.Read(buffer, offset, count);
    public override void Write(byte[] buffer, int offset, int count) => _stream.Write(buffer, offset, count);
    public override void Flush() => _stream.Flush();
    public override long Seek(long offset, SeekOrigin origin) => _stream.Seek(offset, origin);
    public override void SetLength(long value) => _stream.SetLength(value);

    public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) => _stream.BeginRead(buffer, offset, count, callback, state);
    public override int EndRead(IAsyncResult asyncResult) => _stream.EndRead(asyncResult);
    public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) => _stream.BeginWrite(buffer, offset, count, callback, state);
    public override void EndWrite(IAsyncResult asyncResult) => _stream.EndWrite(asyncResult);

    public override int ReadByte() => _stream.ReadByte();
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => _stream.ReadAsync(buffer, offset, count, cancellationToken);
    public override void WriteByte(byte value) => _stream.WriteByte(value);
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => _stream.WriteAsync(buffer, offset, count, cancellationToken);
    public override Task FlushAsync(CancellationToken cancellationToken) => _stream.FlushAsync(cancellationToken);

    public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) => _stream.CopyToAsync(destination, bufferSize, cancellationToken);

#if !NET5_0_OR_GREATER
    public override object? InitializeLifetimeService() => _stream.InitializeLifetimeService();
#endif

    /// <summary>
    /// Execution order: DisposeAsync() => Dispose() => Close(), Dispose is called as first instruction in Close.
    /// </summary>
    public override void Close()
    {
        base.Close();
        _stream.Close();
    }

    public override bool Equals(object? obj) => _stream.Equals(obj);
    public override int GetHashCode() => _stream.GetHashCode();
    public override string ToString() => _stream.ToString()!;
}
