using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Reads each message that arrives by the definition of its kind, and hands it to the handler registered for that kind.
    /// A message that its definition refuses reaches no handler, so handlers need no checks of their own for short or malformed messages.<para />
    /// Register everything first: registering is not safe while another thread dispatches. Dispatching is safe from any number of threads.
    /// </summary>
    /// <typeparam name="TContext">What a message arrives for: the application's session, most often.</typeparam>
    public sealed class MessageDispatcher<TContext>
    {
        private readonly Dictionary<uint, Entry> messages = new Dictionary<uint, Entry>();
        private readonly Dictionary<uint, Entry> gameEvents = new Dictionary<uint, Entry>();
        private readonly Dictionary<uint, Entry> gameActions = new Dictionary<uint, Entry>();

        public void Register<T>(MessageHandler<TContext, T> handler) where T : IGameMessage<T>
        {
            Add(messages, (uint)T.Opcode, new TypedEntry<T>(handler), T.Opcode);
        }

        public void RegisterEvent<T>(MessageHandler<TContext, T> handler) where T : IGameEvent<T>
        {
            Add(gameEvents, (uint)T.EventType, new TypedEntry<T>(handler), T.EventType);
        }

        public void RegisterAction<T>(MessageHandler<TContext, T> handler) where T : IGameAction<T>
        {
            Add(gameActions, (uint)T.ActionType, new TypedEntry<T>(handler), T.ActionType);
        }

        /// <summary>
        /// Registers a handler for the bytes of a kind of message.<para />
        /// With no game event registered, <see cref="GameMessageOpcode.GameEvent"/> can be registered here to get every game event, and the same goes for game actions.
        /// </summary>
        public void Register(GameMessageOpcode opcode, RawMessageHandler<TContext> handler)
        {
            Add(messages, (uint)opcode, new RawEntry(handler), opcode);
        }

        public void RegisterEvent(GameEventType type, RawMessageHandler<TContext> handler)
        {
            Add(gameEvents, (uint)type, new RawEntry(handler), type);
        }

        public void RegisterAction(GameActionType type, RawMessageHandler<TContext> handler)
        {
            Add(gameActions, (uint)type, new RawEntry(handler), type);
        }

        /// <summary>
        /// Hands a whole message, its opcode first, to its handler. What the handler throws comes out of this call.
        /// </summary>
        public DispatchResult Dispatch(TContext context, ReadOnlySpan<byte> message)
        {
            if (message.Length < MessageHeader.Size)
                return DispatchResult.Malformed;

            var opcode = BinaryPrimitives.ReadUInt32LittleEndian(message);

            Dictionary<uint, Entry> entries;
            int headerSize;

            if (opcode == (uint)GameMessageOpcode.GameEvent && gameEvents.Count != 0)
            {
                entries = gameEvents;
                headerSize = MessageHeader.GameEventSize;
            }
            else if (opcode == (uint)GameMessageOpcode.GameAction && gameActions.Count != 0)
            {
                entries = gameActions;
                headerSize = MessageHeader.GameActionSize;
            }
            else
            {
                entries = messages;
                headerSize = MessageHeader.Size;
            }

            if (message.Length < headerSize)
                return DispatchResult.Malformed;

            // The type of an event or an action is the last field of its header
            var kind = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(headerSize - 4));

            if (!entries.TryGetValue(kind, out var entry))
                return DispatchResult.NoHandler;

            return entry.Invoke(context, message.Slice(headerSize)) ? DispatchResult.Handled : DispatchResult.Malformed;
        }

        private static void Add<TKind>(Dictionary<uint, Entry> entries, uint kind, Entry entry, TKind name)
        {
            if (!entries.TryAdd(kind, entry))
                throw new InvalidOperationException($"A handler for {name} is registered already.");
        }

        private abstract class Entry
        {
            /// <returns>False when the message was refused.</returns>
            public abstract bool Invoke(TContext context, ReadOnlySpan<byte> fields);
        }

        private sealed class TypedEntry<T> : Entry where T : IMessageBody<T>
        {
            private readonly MessageHandler<TContext, T> handler;

            public TypedEntry(MessageHandler<TContext, T> handler)
            {
                ArgumentNullException.ThrowIfNull(handler);

                this.handler = handler;
            }

            public override bool Invoke(TContext context, ReadOnlySpan<byte> fields)
            {
                var reader = new MessageReader(fields);

                if (!T.TryRead(ref reader, out var message) || reader.Failed)
                    return false;

                handler(context, in message);

                return true;
            }
        }

        private sealed class RawEntry : Entry
        {
            private readonly RawMessageHandler<TContext> handler;

            public RawEntry(RawMessageHandler<TContext> handler)
            {
                ArgumentNullException.ThrowIfNull(handler);

                this.handler = handler;
            }

            public override bool Invoke(TContext context, ReadOnlySpan<byte> fields)
            {
                handler(context, fields);

                return true;
            }
        }
    }
}
