using System;

using ACE.Server.Network.GameMessages;

using Library = ACE.Networking.Common.Messages;

namespace ACE.Server.Network.GameEvent
{
    public abstract class GameEventMessage : GameMessage
    {
        public GameEventType EventType { get; private set; }

        protected Session Session { get; private set; }

        /// <param name="data">The whole message, as BuildEvent returns it.</param>
        protected GameEventMessage(GameEventType eventType, GameMessageGroup group, Session session, byte[] data) : base(GameMessageOpcode.GameEvent, group, data)
        {
            EventType = eventType;
            Session = session;
        }

        /// <summary>
        /// Returns a whole event as its definition in ACE.Networking writes it, behind the header that every event has. It takes the session's next event number.
        /// </summary>
        protected static byte[] BuildEvent<T>(Session session, in T gameEvent) where T : Library.IGameEvent<T>
        {
            var guid = session.Player != null ? session.Player.Guid.Full : 0;

            var writer = new Library.MessageWriter(stackalloc byte[BuildBufferSize], growable: true);

            try
            {
                Library.MessageHeader.WriteGameEvent(ref writer, guid, session.GameEventSequence++, T.EventType);
                gameEvent.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>
        /// Returns an event that is its header and nothing else. It takes the session's next event number.
        /// </summary>
        protected static byte[] BuildEmptyEvent(Session session, GameEventType eventType)
        {
            var writer = new Library.MessageWriter(stackalloc byte[16]);

            Library.MessageHeader.WriteGameEvent(ref writer, session.Player != null ? session.Player.Guid.Full : 0, session.GameEventSequence++, (Library.GameEventType)eventType);

            return writer.WrittenSpan.ToArray();
        }
    }
}
