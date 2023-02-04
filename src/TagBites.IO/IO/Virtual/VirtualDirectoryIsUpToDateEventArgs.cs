#pragma warning disable CS1591

namespace TagBites.IO.Virtual;

[PublicAPI]
public class VirtualDirectoryIsUpToDateEventArgs : EventArgs
{
    public bool IsUpToDate { get; set; } = true;
}
