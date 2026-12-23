namespace TagBites.IO.Streams;

internal class LengthCheckStream : Stream
{
    private readonly Stream _stream;
    private readonly long _startPosition;
    private readonly long _expectedLength;
    private readonly long _fileLength;
    private long _position;

    public override bool CanRead => _stream.CanRead;
    public override bool CanSeek => _stream.CanSeek;
    public override bool CanWrite => false;
    public override long Length => _stream.Length;
    public override long Position
    {
        get => _stream.Position;
        set
        {
            _stream.Position = value;
            _position = value;
        }
    }

    private LengthCheckStream(Stream stream, long startPosition, long expectedLength, long fileLength)
    {
        _stream = stream;
        _startPosition = startPosition;
        _expectedLength = expectedLength;
        _fileLength = fileLength;
        _position = startPosition;
    }


    public override int Read(byte[] buffer, int offset, int count) => OnRead(_stream.Read(buffer, offset, count), count);
    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return OnRead(await _stream.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false), count);
    }
    private int OnRead(int read, int count)
    {
        _position += read;

        var length = _position - _startPosition;
        if (read == 0 && count > 0 && length < _expectedLength && (length == 0 || length != _fileLength))
            throw new IOException($"The source ended after {length} of {_expectedLength} bytes.");

        return read;
    }

    public override long Seek(long offset, SeekOrigin origin) => _position = _stream.Seek(offset, origin);
    public override void Flush() => _stream.Flush();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _stream.Dispose();

        base.Dispose(disposing);
    }

    public static Stream Wrap(Stream stream, long fileLength)
    {
        long startPosition;
        long? expectedLength;
        try
        {
            startPosition = GetSupportedValue(() => stream.Position) ?? 0;
            expectedLength = GetSupportedValue(() => stream.Length) - startPosition;
        }
        catch
        {
            stream.Dispose();
            throw;
        }

        return expectedLength > 0
            ? new LengthCheckStream(stream, startPosition, expectedLength.Value, fileLength)
            : stream;
    }
    public static long? GetSupportedValue(Func<long> getter)
    {
        try
        {
            return getter();
        }
        catch (Exception e) when (e is NotSupportedException or NotImplementedException or InvalidOperationException)
        {
            return null;
        }
    }
}
