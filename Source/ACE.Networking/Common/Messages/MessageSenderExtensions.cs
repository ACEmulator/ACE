namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Sends messages by their definitions. A message is written on the stack, and into an array from the pool when it is long, so sending allocates nothing.
    /// </summary>
    public static class MessageSenderExtensions
    {
        /// <summary>
        /// Longer messages move to an array from the pool. Most messages are far shorter.
        /// </summary>
        private const int StackBufferSize = 512;

        public static void Send<T>(this IMessageSender sender, in T message) where T : IGameMessage<T>
        {
            var writer = new MessageWriter(stackalloc byte[StackBufferSize], growable: true);

            try
            {
                MessageHeader.Write(ref writer, T.Opcode);

                message.Write(ref writer);

                sender.Send(T.Queue, writer.WrittenSpan);
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>
        /// Sends a game event to a player.
        /// </summary>
        /// <param name="objectId">The object that the event is for: the player's own.</param>
        /// <param name="sequence">The event's number. A world session's events are numbered from 1, and no number may be used twice: the client drops the second.</param>
        public static void SendEvent<T>(this IMessageSender sender, uint objectId, uint sequence, in T gameEvent) where T : IGameEvent<T>
        {
            var writer = new MessageWriter(stackalloc byte[StackBufferSize], growable: true);

            try
            {
                MessageHeader.WriteGameEvent(ref writer, objectId, sequence, T.EventType);

                gameEvent.Write(ref writer);

                sender.Send(MessageHeader.GameEventQueue, writer.WrittenSpan);
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>
        /// Sends a game action to the server.
        /// </summary>
        /// <param name="sequence">The action's number. A world session's actions are numbered from 1.</param>
        public static void SendAction<T>(this IMessageSender sender, uint sequence, in T action) where T : IGameAction<T>
        {
            var writer = new MessageWriter(stackalloc byte[StackBufferSize], growable: true);

            try
            {
                MessageHeader.WriteGameAction(ref writer, sequence, T.ActionType);

                action.Write(ref writer);

                sender.Send(MessageHeader.GameActionQueue, writer.WrittenSpan);
            }
            finally
            {
                writer.Dispose();
            }
        }
    }
}
