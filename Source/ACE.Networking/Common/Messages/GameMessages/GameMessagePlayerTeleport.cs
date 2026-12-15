namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The player's character is about to be somewhere else: the client shows the portal space until its position arrives.
    /// </summary>
    /// <param name="TeleportSequence">The number of this teleport among the character's teleports.</param>
    public readonly record struct GameMessagePlayerTeleport(ushort TeleportSequence) : IGameMessage<GameMessagePlayerTeleport>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PlayerTeleport;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(TeleportSequence);
            writer.Align();
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePlayerTeleport message)
        {
            var teleportSequence = reader.ReadUInt16();

            reader.Align();

            message = new GameMessagePlayerTeleport(teleportSequence);

            return !reader.Failed;
        }
    }
}
