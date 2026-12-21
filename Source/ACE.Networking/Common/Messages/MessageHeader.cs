using System;
using System.Buffers.Binary;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// What a message has in front of its own fields.
    /// </summary>
    public static class MessageHeader
    {
        /// <summary>
        /// The opcode.
        /// </summary>
        public const int Size = 4;

        /// <summary>
        /// The opcode, the object that the event is for, the event's number and its type.
        /// </summary>
        public const int GameEventSize = 16;

        /// <summary>
        /// The opcode, the action's number and its type.
        /// </summary>
        public const int GameActionSize = 12;

        /// <summary>
        /// Game events are sent in this queue.<para />
        /// retail: the client puts them in order in UIQueueManager::HandleOrderingForBlob
        /// </summary>
        public const GameMessageGroup GameEventQueue = GameMessageGroup.UIQueue;

        /// <summary>
        /// Game actions are sent in this queue.<para />
        /// retail: Proto_UI::SendToWeenie
        /// </summary>
        public const GameMessageGroup GameActionQueue = GameMessageGroup.WeenieQueue;

        public static void Write(ref MessageWriter writer, GameMessageOpcode opcode)
        {
            writer.WriteUInt32((uint)opcode);
        }

        /// <param name="objectId">The object that the event is for: the player's own.</param>
        /// <param name="sequence">The event's number. A world session's events are numbered from 1, and the client hands them on in that order.</param>
        public static void WriteGameEvent(ref MessageWriter writer, uint objectId, uint sequence, GameEventType type)
        {
            writer.WriteUInt32((uint)GameMessageOpcode.GameEvent);
            writer.WriteUInt32(objectId);
            writer.WriteUInt32(sequence);
            writer.WriteUInt32((uint)type);
        }

        /// <param name="sequence">The action's number. A world session's actions are numbered from 1.</param>
        public static void WriteGameAction(ref MessageWriter writer, uint sequence, GameActionType type)
        {
            writer.WriteUInt32((uint)GameMessageOpcode.GameAction);
            writer.WriteUInt32(sequence);
            writer.WriteUInt32((uint)type);
        }

        public static bool TryReadOpcode(ReadOnlySpan<byte> message, out GameMessageOpcode opcode)
        {
            if (message.Length < Size)
            {
                opcode = GameMessageOpcode.None;

                return false;
            }

            opcode = (GameMessageOpcode)BinaryPrimitives.ReadUInt32LittleEndian(message);

            return true;
        }

        /// <summary>
        /// Reads the header of a game event. False when the message is another opcode, or too short.
        /// </summary>
        public static bool TryReadGameEvent(ReadOnlySpan<byte> message, out uint objectId, out uint sequence, out GameEventType type)
        {
            if (message.Length < GameEventSize || BinaryPrimitives.ReadUInt32LittleEndian(message) != (uint)GameMessageOpcode.GameEvent)
            {
                objectId = 0;
                sequence = 0;
                type = default;

                return false;
            }

            objectId = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(4));
            sequence = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(8));
            type = (GameEventType)BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(12));

            return true;
        }

        /// <summary>
        /// Reads the header of a game action. False when the message is another opcode, or too short.
        /// </summary>
        public static bool TryReadGameAction(ReadOnlySpan<byte> message, out uint sequence, out GameActionType type)
        {
            if (message.Length < GameActionSize || BinaryPrimitives.ReadUInt32LittleEndian(message) != (uint)GameMessageOpcode.GameAction)
            {
                sequence = 0;
                type = default;

                return false;
            }

            sequence = BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(4));
            type = (GameActionType)BinaryPrimitives.ReadUInt32LittleEndian(message.Slice(8));

            return true;
        }
    }
}
