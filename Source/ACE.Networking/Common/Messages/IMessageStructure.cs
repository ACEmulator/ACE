namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// A group of fields that messages carry, alone or in lists.<para />
    /// A read that fails is told by the reader, as for the simple fields: the structure that comes back then is not to be used.<para />
    /// A list that is always sent is never null in what was read, and one that is null when written is written as empty.
    /// A value that is sent only sometimes is null when it wasn't sent, and isn't sent when it is null.
    /// Two structures or messages with lists are equal only when the lists are the same objects.
    /// </summary>
    public interface IMessageStructure<TSelf> where TSelf : IMessageStructure<TSelf>
    {
        /// <summary>
        /// The fewest bytes that one takes. The count of a list of them is checked against it before anything is allocated.
        /// </summary>
        static abstract int MinSize { get; }

        void Write(ref MessageWriter writer);

        static abstract TSelf Read(ref MessageReader reader);
    }
}
