#pragma warning disable CS1591
using System.ComponentModel;

namespace TagBites.IO.Streams;

[EditorBrowsable(EditorBrowsableState.Never)]
[PublicAPI]
internal class NotifyOnCloseStream : ProxyStream
{
    private Action? _onClosed;

    public NotifyOnCloseStream(Stream stream, Action? onClosed)
        : base(stream)
    {
        _onClosed = onClosed;
    }


    public override void Close()
    {
        base.Close();

        if (_onClosed != null)
        {
            _onClosed();
            _onClosed = null;
        }
    }
}
