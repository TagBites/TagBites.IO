using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#pragma warning disable CS1591

namespace TagBites.IO;

[PublicAPI]
public class VirtualDirectoryEntriesResolveEventArgs : EventArgs
{
    public IList<VirtualDirectoryEntry> Entries { get; internal set; } = null!;
    internal Task? WaitForTask { get; private set; }


    public void WaitFor(Task task)
    {
        if (task == null)
            throw new ArgumentNullException(nameof(task));

        WaitForTask = WaitForTask?.ContinueWith(_ => task) ?? task;
    }
}
