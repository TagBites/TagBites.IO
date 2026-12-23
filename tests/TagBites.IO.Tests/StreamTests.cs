using System.Text;
using TagBites.IO.Streams;
using TagBites.IO.Tests.Core;
using Xunit;

namespace TagBites.IO.Tests;

[Trait("Category", nameof(ProxyStream))]
public class StreamTests
{
    #region ProxyStream

    [Fact]
    public void ProxyStream_NullStream_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new NotifyOnCloseStream(null!, null));
    }

    [Fact]
    public void ProxyStream_Capabilities_MatchInnerStream()
    {
        var inner = new MemoryStream();
        using var stream = new NotifyOnCloseStream(inner, null);

        Assert.Equal(inner.CanRead, stream.CanRead);
        Assert.Equal(inner.CanWrite, stream.CanWrite);
        Assert.Equal(inner.CanSeek, stream.CanSeek);
        Assert.Equal(inner.CanTimeout, stream.CanTimeout);
    }

    [Fact]
    public void ProxyStream_Write_GoesToInnerStream()
    {
        var inner = new MemoryStream();
        using (var stream = new NotifyOnCloseStream(inner, null))
            stream.Write(Encoding.UTF8.GetBytes("content"), 0, 7);

        Assert.Equal("content", Encoding.UTF8.GetString(inner.ToArray()));
    }

    [Fact]
    public void ProxyStream_Read_ReadsFromInnerStream()
    {
        using var stream = new NotifyOnCloseStream(ToStream("content"), null);
        var buffer = new byte[7];

        var read = stream.Read(buffer, 0, buffer.Length);

        Assert.Equal(7, read);
        Assert.Equal("content", Encoding.UTF8.GetString(buffer));
    }

    [Fact]
    public async Task ProxyStream_ReadAsync_ReadsFromInnerStreamAsync()
    {
        await using var stream = new NotifyOnCloseStream(ToStream("content"), null);
        var buffer = new byte[7];

        var read = await stream.ReadAsync(buffer, 0, buffer.Length);

        Assert.Equal(7, read);
        Assert.Equal("content", Encoding.UTF8.GetString(buffer));
    }

    [Fact]
    public void ProxyStream_LengthAndPosition_MatchInnerStream()
    {
        var inner = ToStream("content");
        using var stream = new NotifyOnCloseStream(inner, null);

        stream.Position = 3;

        Assert.Equal(7, stream.Length);
        Assert.Equal(3, stream.Position);
        Assert.Equal(3, inner.Position);
    }

    [Fact]
    public void ProxyStream_Seek_MovesInnerStream()
    {
        var inner = ToStream("content");
        using var stream = new NotifyOnCloseStream(inner, null);

        var position = stream.Seek(-2, SeekOrigin.End);

        Assert.Equal(5, position);
        Assert.Equal(5, inner.Position);
    }

    [Fact]
    public void ProxyStream_SetLength_TruncatesInnerStream()
    {
        var inner = ToStream("content");
        using var stream = new NotifyOnCloseStream(inner, null);

        stream.SetLength(3);

        Assert.Equal(3, inner.Length);
    }

    [Fact]
    public void ProxyStream_ReadByteAndWriteByte_GoThroughInnerStream()
    {
        var inner = new MemoryStream();
        using var stream = new NotifyOnCloseStream(inner, null);

        stream.WriteByte(42);
        stream.Position = 0;

        Assert.Equal(42, stream.ReadByte());
        Assert.Equal(-1, stream.ReadByte());
    }

    [Fact]
    public void ProxyStream_BeginEndWrite_WritesToInnerStream()
    {
        var inner = new MemoryStream();
        using (var stream = new NotifyOnCloseStream(inner, null))
        {
            var buffer = Encoding.UTF8.GetBytes("content");
            stream.EndWrite(stream.BeginWrite(buffer, 0, buffer.Length, null!, null!));
        }

        Assert.Equal("content", Encoding.UTF8.GetString(inner.ToArray()));
    }

    [Fact]
    public void ProxyStream_BeginEndRead_ReadsFromInnerStream()
    {
        using var stream = new NotifyOnCloseStream(ToStream("content"), null);
        var buffer = new byte[7];

        var read = stream.EndRead(stream.BeginRead(buffer, 0, buffer.Length, null!, null!));

        Assert.Equal(7, read);
        Assert.Equal("content", Encoding.UTF8.GetString(buffer));
    }

    [Fact]
    public void ProxyStream_Flush_DoesNotThrow()
    {
        using var stream = new NotifyOnCloseStream(new MemoryStream(), null);

        stream.WriteByte(1);
        stream.Flush();
    }

    [Fact]
    public async Task ProxyStream_FlushAsync_DoesNotThrowAsync()
    {
        await using var stream = new NotifyOnCloseStream(new MemoryStream(), null);

        stream.WriteByte(1);
        await stream.FlushAsync();
    }

    [Fact]
    public async Task ProxyStream_CopyToAsync_CopiesInnerContentAsync()
    {
        await using var stream = new NotifyOnCloseStream(ToStream("content"), null);
        using var target = new MemoryStream();

        await stream.CopyToAsync(target);

        Assert.Equal("content", Encoding.UTF8.GetString(target.ToArray()));
    }

    [Fact]
    public void ProxyStream_Timeouts_ThrowLikeTheInnerStream()
    {
        using var stream = new NotifyOnCloseStream(new MemoryStream(), null);

        // MemoryStream does not support timeouts, and the proxy forwards that behavior instead of inventing its own.
        Assert.False(stream.CanTimeout);
        Assert.Throws<InvalidOperationException>(() => stream.ReadTimeout);
        Assert.Throws<InvalidOperationException>(() => stream.WriteTimeout);
    }

    [Fact]
    public void ProxyStream_EqualsAndHashCode_ComeFromInnerStream()
    {
        var inner = new MemoryStream();
        using var stream = new NotifyOnCloseStream(inner, null);

        Assert.True(stream.Equals(inner));
        Assert.Equal(inner.GetHashCode(), stream.GetHashCode());
        Assert.Equal(inner.ToString(), stream.ToString());
    }

    [Fact]
    public void ProxyStream_Close_ClosesInnerStream()
    {
        var inner = new MemoryStream();
        var stream = new NotifyOnCloseStream(inner, null);

        stream.Close();

        Assert.False(inner.CanRead);
    }

    #endregion

    #region NotifyOnCloseStream

    [Fact]
    public void NotifyOnCloseStream_Close_InvokesCallback()
    {
        var closed = 0;
        var stream = new NotifyOnCloseStream(new MemoryStream(), () => closed++);

        stream.Close();

        Assert.Equal(1, closed);
    }

    [Fact]
    public void NotifyOnCloseStream_Dispose_InvokesCallback()
    {
        var closed = 0;
        using (new NotifyOnCloseStream(new MemoryStream(), () => closed++))
        { }

        Assert.Equal(1, closed);
    }

    [Fact]
    public void NotifyOnCloseStream_ClosedTwice_InvokesCallbackOnce()
    {
        var closed = 0;
        var stream = new NotifyOnCloseStream(new MemoryStream(), () => closed++);

        stream.Close();
        stream.Close();

        Assert.Equal(1, closed);
    }

    [Fact]
    public void NotifyOnCloseStream_NullCallback_DoesNotThrow()
    {
        var stream = new NotifyOnCloseStream(new MemoryStream(), null);

        stream.Close();
    }

    [Fact]
    public void NotifyOnCloseStream_Callback_RunsAfterInnerStreamIsClosed()
    {
        var inner = new MemoryStream();
        var closedWhileRunning = true;
        var stream = new NotifyOnCloseStream(inner, () => closedWhileRunning = !inner.CanRead);

        stream.Close();

        Assert.True(closedWhileRunning);
    }

    #endregion

    #region LengthCheckStream

    [Fact]
    public async Task LengthCheckStream_ShorterContent_EveryReadThrowsIOExceptionAsync()
    {
        Assert.Throws<IOException>(() => CreateShorter().CopyTo(Stream.Null));
        Assert.Throws<IOException>(() => CreateShorter().ReadByte());
        Assert.Throws<IOException>(() => CreateShorter().Read(new byte[1].AsSpan()));
        Assert.Throws<IOException>(() => EndRead(CreateShorter()));
        await Assert.ThrowsAsync<IOException>(() => CreateShorter().CopyToAsync(Stream.Null));
        await Assert.ThrowsAsync<IOException>(() => CreateShorter().ReadAsync(new byte[1].AsMemory()).AsTask());

        static Stream CreateShorter() => LengthCheckStream.Wrap(new DeclaredLengthStream([], 7), 0);
        static int EndRead(Stream stream) => stream.EndRead(stream.BeginRead(new byte[1], 0, 1, null, null));
    }

    [Fact]
    public void LengthCheckStream_EmptyBuffer_ReadsNothing()
    {
        using var stream = LengthCheckStream.Wrap(ToStream("content"), 0);

        Assert.Equal(0, stream.Read([], 0, 0));
        Assert.Equal("content", ReadAllText(stream));
    }

    [Fact]
    public void LengthCheckStream_StartsInTheMiddle_ReadsTheRest()
    {
        var inner = ToStream("content");
        inner.Position = 3;
        using var stream = LengthCheckStream.Wrap(inner, 0);

        Assert.Equal("tent", ReadAllText(stream));

        stream.Position = 0;
        Assert.Equal("content", ReadAllText(stream));

        stream.Seek(-2, SeekOrigin.End);
        Assert.Equal("nt", ReadAllText(stream));
    }

    [Fact]
    public void LengthCheckStream_Close_ClosesInnerStream()
    {
        var inner = ToStream("content");
        var stream = LengthCheckStream.Wrap(inner, 0);

        stream.Close();

        Assert.False(inner.CanRead);
    }

    [Fact]
    public void LengthCheckStream_FailingLength_ClosesInnerStream()
    {
        var inner = new FailingLengthStream(new IOException("The connection was lost."));

        Assert.Throws<IOException>(() => LengthCheckStream.Wrap(inner, 0));

        Assert.False(inner.CanRead);
    }

    [Theory]
    [InlineData(typeof(NotSupportedException))]
    [InlineData(typeof(NotImplementedException))]
    [InlineData(typeof(InvalidOperationException))]
    public void LengthCheckStream_UnavailableLength_ReturnsInnerStream(Type exceptionType)
    {
        using var inner = new FailingLengthStream((Exception)Activator.CreateInstance(exceptionType)!);

        Assert.Same(inner, LengthCheckStream.Wrap(inner, 7));
    }

    #endregion

    #region DelayWriteStream

    [Fact]
    public void DelayWriteStream_Close_PassesRewoundStreamToCallback()
    {
        var written = string.Empty;
        var stream = new DelayWriteStream(x => written = ReadAllText(x));

        stream.Write(Encoding.UTF8.GetBytes("content"), 0, 7);
        stream.Close();

        Assert.Equal("content", written);
    }

    [Fact]
    public void DelayWriteStream_NothingWritten_StillInvokesCallback()
    {
        var invoked = false;
        var stream = new DelayWriteStream(_ => invoked = true);

        stream.Close();

        Assert.True(invoked);
    }

    [Fact]
    public void DelayWriteStream_ClosedTwice_InvokesCallbackOnce()
    {
        var invoked = 0;
        var stream = new DelayWriteStream(_ => invoked++);

        stream.Close();
        stream.Close();

        Assert.Equal(1, invoked);
    }

    [Fact]
    public void DelayWriteStream_SetReadonly_ReportsCanWriteFalse()
    {
        var stream = new DelayWriteStream(_ => { });

        Assert.True(stream.CanWrite);

        stream.SetReadonly();

        Assert.False(stream.CanWrite);
    }

    [Fact]
    public void DelayWriteStream_Close_InvokesOnDisposedAfterClosing()
    {
        var order = new List<string>();
        var stream = new DelayWriteStream(new MemoryStream(), _ => order.Add("closing"), () => order.Add("disposed"));

        stream.Close();

        Assert.Equal(["closing", "disposed"], order);
    }

    [Fact]
    public void DelayWriteStream_ClosingThrows_StillInvokesOnDisposed()
    {
        var disposed = false;
        var stream = new DelayWriteStream(new MemoryStream(), _ => throw new InvalidOperationException(), () => disposed = true);

        Assert.Throws<InvalidOperationException>(() => stream.Close());
        Assert.True(disposed);
    }

    [Fact]
    public void DelayWriteStream_AsyncCallback_Close_RunsCallback()
    {
        var written = string.Empty;
        var stream = new DelayWriteStream(new MemoryStream(), x =>
        {
            written = ReadAllText(x);
            return Task.CompletedTask;
        });

        stream.Write(Encoding.UTF8.GetBytes("content"), 0, 7);
        stream.Close();

        Assert.Equal("content", written);
    }

    [Fact]
    public async Task DelayWriteStream_AsyncCallback_DisposeAsync_RunsCallbackAsync()
    {
        var written = string.Empty;
        var stream = new DelayWriteStream(new MemoryStream(), x =>
        {
            written = ReadAllText(x);
            return Task.CompletedTask;
        });

        await stream.WriteAsync(Encoding.UTF8.GetBytes("content"), 0, 7);
        await stream.DisposeAsync();

        Assert.Equal("content", written);
    }

    [Fact]
    public void DelayWriteStream_CreateUsingTempFile_InitContentIsReadable()
    {
        using var stream = DelayWriteStream.CreateUsingTempFile(x => x.Write(Encoding.UTF8.GetBytes("content"), 0, 7));

        var buffer = new byte[7];
        var read = stream.Read(buffer, 0, buffer.Length);

        Assert.Equal(7, read);
        Assert.Equal("content", Encoding.UTF8.GetString(buffer));
    }

    [Fact]
    public void DelayWriteStream_CreateUsingTempFile_Close_DeletesTempFile()
    {
        var path = string.Empty;
        var stream = DelayWriteStream.CreateUsingTempFile(null, x => path = ((FileStream)x).Name);

        stream.Close();

        Assert.NotEqual(string.Empty, path);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void DelayWriteStream_CreateUsingTempFile_InitThrows_RethrowsException()
    {
        Assert.Throws<InvalidOperationException>(() => DelayWriteStream.CreateUsingTempFile(_ => throw new InvalidOperationException()));
    }

    [Fact]
    public async Task DelayWriteStream_CreateUsingTempFileAsync_Close_DeletesTempFileAsync()
    {
        var path = string.Empty;
        var stream = await DelayWriteStream.CreateUsingTempFileAsync(null, x =>
        {
            path = ((FileStream)x).Name;
            return Task.CompletedTask;
        });

        await stream.DisposeAsync();

        Assert.NotEqual(string.Empty, path);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task DelayWriteStream_CreateUsingTempFileAsync_InitThrows_RethrowsExceptionAsync()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DelayWriteStream.CreateUsingTempFileAsync(_ => throw new InvalidOperationException()));
    }

    #endregion

    private static MemoryStream ToStream(string content) => new(Encoding.UTF8.GetBytes(content));
    private static string ReadAllText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);
        return reader.ReadToEnd();
    }

    private sealed class FailingLengthStream(Exception exception) : MemoryStream
    {
        public override long Length => throw exception;
    }
}
