namespace TagBites.IO.Tests.Core;

internal sealed class DeclaredLengthStream(byte[] content, long? length, bool supportsPosition = true) : Stream
{
    private readonly MemoryStream _inner = new(content);

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => length ?? throw new NotSupportedException();
    public override long Position
    {
        get => supportsPosition ? _inner.Position : throw new NotSupportedException();
        set => throw new NotSupportedException();
    }


    public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
