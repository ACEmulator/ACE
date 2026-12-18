using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The client's request to say something in a chat room, such as General or Trade. The server answers it with a response,
    /// and tells the others in the room with an event.<para />
    /// The room is named by its id, or by its name when <see cref="RoomName"/> is set. The retail client only ever sent the id.<para />
    /// The message says its own size twice. Both are written, and neither is checked when it is read.
    /// </summary>
    public readonly record struct GameMessageTurbineChatRequest : IGameMessage<GameMessageTurbineChatRequest>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.TurbineChat;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public uint TargetType { get; init; }

        public uint TargetId { get; init; }

        public uint TransportType { get; init; }

        public uint TransportId { get; init; }

        public uint Cookie { get; init; }

        /// <summary>
        /// The number of the request, which the response repeats. The retail client counts its requests from 1.
        /// </summary>
        public uint ContextId { get; init; }

        /// <summary>
        /// The room, by the id that the list of the character's rooms gave for it. Not sent when <see cref="RoomName"/> is set.
        /// </summary>
        public uint RoomId { get; init; }

        /// <summary>
        /// The room by its name, or null to name it by <see cref="RoomId"/>.
        /// </summary>
        public string RoomName { get; init; }

        public string Text { get; init; }

        /// <summary>
        /// The character that says it.
        /// </summary>
        public uint SenderId { get; init; }

        public int Result { get; init; }

        /// <summary>
        /// The kind of room.
        /// </summary>
        public ChatType ChatType { get; init; }

        public void Write(ref MessageWriter writer)
        {
            var method = RoomName != null ? ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYNAME : ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYID;
            var start = writer.Length;

            writer.WriteUInt32(0);
            writer.WriteUInt32((uint)ChatNetworkBlobType.NETBLOB_REQUEST_BINARY);
            writer.WriteUInt32((uint)method);
            writer.WriteUInt32(TargetType);
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32(TransportType);
            writer.WriteUInt32(TransportId);
            writer.WriteUInt32(Cookie);

            var payloadStart = writer.Length;

            writer.WriteUInt32(0);
            writer.WriteUInt32(ContextId);

            // The response and the method, which both repeat how the room is named
            writer.WriteUInt32((uint)method);
            writer.WriteUInt32((uint)method);

            if (RoomName != null)
                writer.WriteWideString(RoomName);
            else
                writer.WriteUInt32(RoomId);

            writer.WriteWideString(Text);
            writer.WriteUInt32(TurbineChatEvent.ExtraDataSize);
            writer.WriteUInt32(SenderId);
            writer.WriteInt32(Result);
            writer.WriteUInt32((uint)ChatType);

            // Each size is of what follows it
            writer.WriteUInt32At(start, (uint)(writer.Length - start - 4));
            writer.WriteUInt32At(payloadStart, (uint)(writer.Length - payloadStart - 4));
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageTurbineChatRequest message)
        {
            reader.ReadUInt32();

            var blobType = (ChatNetworkBlobType)reader.ReadUInt32();
            var method = (ChatNetworkBlobDispatchType)reader.ReadUInt32();
            var targetType = reader.ReadUInt32();
            var targetId = reader.ReadUInt32();
            var transportType = reader.ReadUInt32();
            var transportId = reader.ReadUInt32();
            var cookie = reader.ReadUInt32();

            reader.ReadUInt32();

            var contextId = reader.ReadUInt32();

            reader.ReadUInt32();
            reader.ReadUInt32();

            uint roomId = 0;
            string roomName = null;

            if (blobType != ChatNetworkBlobType.NETBLOB_REQUEST_BINARY)
                reader.Fail();
            else if (method == ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYID)
                roomId = reader.ReadUInt32();
            else if (method == ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYNAME)
                roomName = reader.ReadWideString();
            else
                reader.Fail();

            var text = reader.ReadWideString();

            if (reader.ReadUInt32() != TurbineChatEvent.ExtraDataSize)
                reader.Fail();

            var senderId = reader.ReadUInt32();
            var result = reader.ReadInt32();
            var chatType = (ChatType)reader.ReadUInt32();

            message = new GameMessageTurbineChatRequest
            {
                TargetType = targetType,
                TargetId = targetId,
                TransportType = transportType,
                TransportId = transportId,
                Cookie = cookie,
                ContextId = contextId,
                RoomId = roomId,
                RoomName = roomName,
                Text = text,
                SenderId = senderId,
                Result = result,
                ChatType = chatType,
            };

            return !reader.Failed;
        }
    }
}
