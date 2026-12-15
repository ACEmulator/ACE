using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Changes the sky or plays a sound for everyone, by the word of an admin.
    /// </summary>
    public readonly record struct GameMessageAdminEnvirons(EnvironChangeType Change) : IGameMessage<GameMessageAdminEnvirons>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.AdminEnvirons;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Change);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageAdminEnvirons message)
        {
            var change = (EnvironChangeType)reader.ReadUInt32();

            message = new GameMessageAdminEnvirons(change);

            return !reader.Failed;
        }
    }
}
