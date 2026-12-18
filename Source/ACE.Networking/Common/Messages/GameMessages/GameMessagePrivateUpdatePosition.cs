using ACE.Entity;
using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: one of its remembered places has changed, such as its lifestone's.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same place.</param>
    public readonly record struct GameMessagePrivateUpdatePosition(
        byte Sequence,
        PositionType Type,
        WorldPosition Position) : IGameMessage<GameMessagePrivateUpdatePosition>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdatePosition;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Type);
            writer.WritePosition(Position);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdatePosition message)
        {
            var sequence = reader.ReadByte();
            var type = (PositionType)reader.ReadUInt32();
            var position = reader.ReadPosition();

            message = new GameMessagePrivateUpdatePosition(sequence, type, position);

            return !reader.Failed;
        }
    }
}
