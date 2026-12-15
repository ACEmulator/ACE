namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to take back the deletion of a character.
    /// </summary>
    public readonly record struct GameMessageCharacterRestore(uint CharacterId) : IGameMessage<GameMessageCharacterRestore>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterRestore;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterRestore message)
        {
            var characterId = reader.ReadUInt32();

            message = new GameMessageCharacterRestore(characterId);

            return !reader.Failed;
        }
    }
}
