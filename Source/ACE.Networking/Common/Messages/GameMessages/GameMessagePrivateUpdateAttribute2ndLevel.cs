using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// For the player's own character: how much health, stamina or mana it has now.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the same vital.</param>
    public readonly record struct GameMessagePrivateUpdateAttribute2ndLevel(
        byte Sequence,
        Vital Vital,
        uint Current) : IGameMessage<GameMessagePrivateUpdateAttribute2ndLevel>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PrivateUpdateAttribute2ndLevel;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32((uint)Vital);
            writer.WriteUInt32(Current);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePrivateUpdateAttribute2ndLevel message)
        {
            var sequence = reader.ReadByte();
            var vital = (Vital)reader.ReadUInt32();
            var current = reader.ReadUInt32();

            message = new GameMessagePrivateUpdateAttribute2ndLevel(sequence, vital, current);

            return !reader.Failed;
        }
    }
}
