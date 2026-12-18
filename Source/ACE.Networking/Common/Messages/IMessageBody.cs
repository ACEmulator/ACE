namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// The fields of one kind of message, defined once for the side that writes it and the side that reads it.<para />
    /// The fields come after the message's header: the opcode, or what a game event or a game action has in front of its own fields.
    /// </summary>
    public interface IMessageBody<TSelf> where TSelf : IMessageBody<TSelf>
    {
        void Write(ref MessageWriter writer);

        /// <summary>
        /// Reads the fields. False when the message is too short, or holds what its kind can't.
        /// </summary>
        static abstract bool TryRead(ref MessageReader reader, out TSelf message);
    }
}
