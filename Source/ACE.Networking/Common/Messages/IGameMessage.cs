namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// A message with an opcode of its own.
    /// </summary>
    public interface IGameMessage<TSelf> : IMessageBody<TSelf> where TSelf : IGameMessage<TSelf>
    {
        static abstract GameMessageOpcode Opcode { get; }

        /// <summary>
        /// The queue that the message is sent in.
        /// </summary>
        static abstract GameMessageGroup Queue { get; }
    }
}
