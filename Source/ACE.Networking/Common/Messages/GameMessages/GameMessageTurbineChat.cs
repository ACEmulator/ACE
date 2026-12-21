using System;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A message of the chat rooms, such as General and Trade, from the server: something that was said in a room, or the answer to the client's own request to say something.
    /// One of <see cref="Event"/> and <see cref="Response"/> is set, and it decides which of the two is sent.<para />
    /// The retail client hands these to a separate chat library, so the layout is taken from captures and not from the client's code.<para />
    /// The message says its own size twice. Both are written, and neither is checked when it is read: the server of today writes them 8 too large.
    /// </summary>
    public readonly record struct GameMessageTurbineChat : IGameMessage<GameMessageTurbineChat>
    {
        // In an event, the number that means something said in a room
        private const uint RoomTextEvent = 1;

        public static GameMessageOpcode Opcode => GameMessageOpcode.TurbineChat;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        /// <summary>
        /// For a response, how the request named its room. An event is always sent with 1, which there means something said in a room.
        /// </summary>
        public ChatNetworkBlobDispatchType DispatchType { get; init; }

        public uint TargetType { get; init; }

        public uint TargetId { get; init; }

        public uint TransportType { get; init; }

        public uint TransportId { get; init; }

        public uint Cookie { get; init; }

        /// <summary>
        /// Something said in a room.
        /// </summary>
        public TurbineChatEvent? Event { get; init; }

        /// <summary>
        /// The answer to the client's request. It is sent only when <see cref="Event"/> is null.
        /// </summary>
        public TurbineChatResponse? Response { get; init; }

        /// <exception cref="InvalidOperationException">Neither an event nor a response is set.</exception>
        public void Write(ref MessageWriter writer)
        {
            if (Event == null && Response == null)
                throw new InvalidOperationException("A chat message from the server is an event or a response, and neither is set.");

            var start = writer.Length;

            writer.WriteUInt32(0);
            writer.WriteUInt32((uint)(Event != null ? ChatNetworkBlobType.NETBLOB_EVENT_BINARY : ChatNetworkBlobType.NETBLOB_RESPONSE_BINARY));
            writer.WriteUInt32(Event != null ? RoomTextEvent : (uint)DispatchType);
            writer.WriteUInt32(TargetType);
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32(TransportType);
            writer.WriteUInt32(TransportId);
            writer.WriteUInt32(Cookie);

            var payloadStart = writer.Length;

            writer.WriteUInt32(0);

            if (Event != null)
                Event.GetValueOrDefault().Write(ref writer);
            else
                Response.GetValueOrDefault().Write(ref writer);

            // Each size is of what follows it
            writer.WriteUInt32At(start, (uint)(writer.Length - start - 4));
            writer.WriteUInt32At(payloadStart, (uint)(writer.Length - payloadStart - 4));
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageTurbineChat message)
        {
            reader.ReadUInt32();

            var blobType = (ChatNetworkBlobType)reader.ReadUInt32();
            var dispatchType = (ChatNetworkBlobDispatchType)reader.ReadUInt32();
            var targetType = reader.ReadUInt32();
            var targetId = reader.ReadUInt32();
            var transportType = reader.ReadUInt32();
            var transportId = reader.ReadUInt32();
            var cookie = reader.ReadUInt32();

            reader.ReadUInt32();

            TurbineChatEvent? chatEvent = null;
            TurbineChatResponse? response = null;

            if (blobType == ChatNetworkBlobType.NETBLOB_EVENT_BINARY && (uint)dispatchType == RoomTextEvent)
                chatEvent = TurbineChatEvent.Read(ref reader);
            else if (blobType == ChatNetworkBlobType.NETBLOB_RESPONSE_BINARY)
                response = TurbineChatResponse.Read(ref reader);
            else
                reader.Fail();

            message = new GameMessageTurbineChat
            {
                DispatchType = dispatchType,
                TargetType = targetType,
                TargetId = targetId,
                TransportType = transportType,
                TransportId = transportId,
                Cookie = cookie,
                Event = chatEvent,
                Response = response,
            };

            return !reader.Failed;
        }
    }
}
