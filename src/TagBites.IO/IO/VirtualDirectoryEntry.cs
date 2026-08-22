using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

#pragma warning disable CS1591

namespace TagBites.IO;

[PublicAPI]
public readonly struct VirtualDirectoryEntry
{
    public string Name { get; }
    internal object Value { get; }
    public IList<string> Aliases { get; }
    public IList<VirtualDirectoryEntry> Entries => (Value as VirtualDirectory)?.Entries ?? Array.Empty<VirtualDirectoryEntry>();

    public VirtualDirectoryEntry(string name)
        : this((object)new VirtualDirectory(), name)
    { }
    public VirtualDirectoryEntry(string name, IList<string> aliases)
        : this((object)new VirtualDirectory(), name, aliases)
    { }
    public VirtualDirectoryEntry(string name, params string[] aliases)
        : this((object)new VirtualDirectory(), name, aliases)
    { }
    public VirtualDirectoryEntry(VirtualDirectory directory, string name)
        : this((object)directory, name)
    { }
    public VirtualDirectoryEntry(VirtualDirectory directory, string name, IList<string> aliases)
        : this((object)directory, name, aliases)
    { }
    public VirtualDirectoryEntry(VirtualDirectory directory, string name, params string[] aliases)
        : this((object)directory, name, aliases)
    { }
    public VirtualDirectoryEntry(IFileSystemLink link, string name)
        : this((object)link, name)
    { }
    public VirtualDirectoryEntry(IFileSystemLink link, string name, IList<string> aliases)
        : this((object)link, name, aliases)
    { }
    public VirtualDirectoryEntry(IFileSystemLink link, string name, params string[] aliases)
        : this((object)link, name, aliases)
    { }
    private VirtualDirectoryEntry(object value, string name, IList<string>? aliases = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(name));

        Name = name;
        Value = value ?? throw new ArgumentNullException(nameof(value));
        Aliases = aliases?.Count > 0
            ? new ReadOnlyCollection<string>(aliases.ToArray())
            : Array.Empty<string>();
    }
}
