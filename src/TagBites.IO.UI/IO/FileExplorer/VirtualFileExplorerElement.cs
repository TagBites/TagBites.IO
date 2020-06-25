using System;

namespace TagBites.IO
{
    public class VirtualFileExplorerElement
    {
        internal VirtualFileExplorerElement Parent { get; private set; }


        internal void SetChild(VirtualFileExplorerElement value, bool setChild)
        {
            if (setChild && value.Parent != null)
                throw new InvalidOperationException();

            value.Parent = setChild ? this : null;
        }
    }
}
