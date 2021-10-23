using System;
using System.IO;

namespace TagBites.IO.Streams
{
    internal class NotifyOnCloseStream : ProxyStream
    {
        private Action _onDisposed;

        public NotifyOnCloseStream(Stream stream, Action onDisposed)
            : base(stream)
        {
            _onDisposed = onDisposed;
        }


        public override void Close()
        {
            base.Close();

            if (_onDisposed != null)
            {
                _onDisposed();
                _onDisposed = null;
            }
        }
    }
}
