using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#pragma warning disable CS1591

namespace TagBites.IO;

[PublicAPI]
public class VirtualDirectoryIsUpToDateEventArgs : EventArgs
{
    public bool IsUpToDate { get; set; } = true;
}
