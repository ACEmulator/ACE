using ACE.Entity;
using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For an object that the player can see: one of its remembered places has changed.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same place.</param>
    public readonly record struct GameMessagePublicUpdatePosition(
        byte Sequence,
        uint ObjectId,
        PositionType Type,
        WorldPosition Position) : IGameMessage<GameMessagePublicUpdatePosition>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PublicUpdatePosition;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Type);
            writer.WritePosition(Position);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePublicUpdatePosition message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var type = (PositionType)reader.ReadUInt32();
            var position = reader.ReadPosition();

            message = new GameMessagePublicUpdatePosition(sequence, objectId, type, position);

            return !reader.Failed;
        }
    }
}
