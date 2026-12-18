namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// An entry of a hash table that a message carries, whose key is a number: the key and what it stands for.
    /// <see cref="TableOrder"/> can put such entries in the order that retail's servers sent them in.<para />
    /// A table is sent as its number of entries and its number of buckets, in 16 bits each, and then the entries.
    /// An entry whose key is a text is a plain <see cref="IMessageStructure{TSelf}"/>.<para />
    /// retail: PackableHashTable
    /// </summary>
    public interface ITableEntry<TSelf> : IMessageStructure<TSelf> where TSelf : ITableEntry<TSelf>
    {
        uint Key { get; }
    }
}
