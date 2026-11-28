using System;

namespace ACE.Server.Physics.Common
{
    /// <summary>
    /// The cells an EnvCell can see, keyed by cell ID, in the order they were added.
    /// </summary>
    public sealed class VisibleCellMap
    {
        private uint[] keys;
        private EnvCell[] cells;
        private int count;

        public VisibleCellMap(int capacity = 0)
        {
            keys = capacity > 0 ? new uint[capacity] : Array.Empty<uint>();
            cells = capacity > 0 ? new EnvCell[capacity] : Array.Empty<EnvCell>();
        }

        public int Count => count;

        public ArraySegment<EnvCell> Values => new ArraySegment<EnvCell>(cells, 0, count);

        public bool ContainsKey(uint cellID)
        {
            return IndexOf(cellID) >= 0;
        }

        public bool TryGetValue(uint cellID, out EnvCell envCell)
        {
            var index = IndexOf(cellID);

            envCell = index >= 0 ? cells[index] : null;

            return index >= 0;
        }

        public void Add(uint cellID, EnvCell envCell)
        {
            if (IndexOf(cellID) >= 0)
                throw new ArgumentException($"An item with the same key has already been added. Key: {cellID}");

            if (count == keys.Length)
            {
                var capacity = Math.Max(4, keys.Length * 2);
                Array.Resize(ref keys, capacity);
                Array.Resize(ref cells, capacity);
            }

            keys[count] = cellID;
            cells[count] = envCell;
            count++;
        }

        public bool Remove(uint cellID)
        {
            var index = IndexOf(cellID);

            if (index < 0)
                return false;

            count--;
            Array.Copy(keys, index + 1, keys, index, count - index);
            Array.Copy(cells, index + 1, cells, index, count - index);
            cells[count] = null;

            return true;
        }

        private int IndexOf(uint cellID)
        {
            return Array.IndexOf(keys, cellID, 0, count);
        }
    }
}
