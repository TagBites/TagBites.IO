using System.Collections.Generic;

namespace TagBites.IO
{
    /// <summary>
    /// Provides a container to store user's metadata.
    /// </summary>
    public class FileSystemLinkBag
    {
        private List<(string Key, object Value)> _data;

        /// <summary>
        /// Gets or sets value related to key.
        /// </summary>
        /// <param name="key">Key.</param>
        public object this[string key]
        {
            get
            {
                var index = IndexOf(key);
                return index >= 0 ? _data[index].Value : null;
            }
            set
            {
                if (value == null)
                {
                    var index = IndexOf(key);
                    if (index >= 0)
                        _data.RemoveAt(index);
                }
                else
                {
                    var index = IndexOf(key);
                    if (index >= 0)
                        _data[index] = (key, value);
                    else
                    {
                        _data ??= new List<(string Key, object Value)>();
                        _data.Add((key, value));
                    }
                }
            }
        }


        private int IndexOf(string key)
        {
            if (_data != null)
            {
                for (var i = 0; i < _data.Count; i++)
                    if (_data[i].Key == key)
                        return i;
            }

            return -1;
        }
    }
}
