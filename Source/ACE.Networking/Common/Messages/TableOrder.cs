using System;
using System.Collections.Generic;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The order that a retail server sent the entries of a hash table in: bucket by bucket, as its own table held them.<para />
    /// The client takes the entries in any order. A server that wants its messages to be the bytes that retail's were sorts them first.
    /// </summary>
    public static class TableOrder
    {
        /// <summary>
        /// Sorts entries by the bucket that their key falls in, and by key within a bucket.
        /// </summary>
        /// <param name="buckets">The number of buckets of the table, which each kind of table has its own.</param>
        public static void Sort<T>(Span<T> entries, int buckets) where T : ITableEntry<T>
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(buckets);

            entries.Sort(new BucketComparer<T>((uint)buckets));
        }

        private readonly struct BucketComparer<T> : IComparer<T> where T : ITableEntry<T>
        {
            private readonly uint buckets;

            public BucketComparer(uint buckets)
            {
                this.buckets = buckets;
            }

            public int Compare(T a, T b)
            {
                var result = (a.Key % buckets).CompareTo(b.Key % buckets);

                return result != 0 ? result : a.Key.CompareTo(b.Key);
            }
        }
    }
}
