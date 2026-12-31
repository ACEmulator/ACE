using System;
using System.Collections.Generic;

using ACE.Networking.Common.Messages;

namespace ACE.Server.Network.Structure
{
    public static class TableExtensions
    {
        /// <summary>
        /// The entries of a hash table to send, in the order that retail's servers sent them.
        /// </summary>
        /// <param name="buckets">The number of buckets that the order goes by.</param>
        public static TEntry[] ToTable<TKey, TValue, TEntry>(this Dictionary<TKey, TValue> values, int buckets, Func<TKey, TValue, TEntry> toEntry) where TEntry : ITableEntry<TEntry>
        {
            var table = new TEntry[values.Count];
            var i = 0;

            foreach (var kvp in values)
                table[i++] = toEntry(kvp.Key, kvp.Value);

            TableOrder.Sort<TEntry>(table, buckets);

            return table;
        }
    }
}
