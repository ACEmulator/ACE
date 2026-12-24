namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Enters the world as a character.
    /// </summary>
    /// <param name="Account">The account's name as the character list gave it.</param>
    public readonly record struct GameMessageCharacterEnterWorld(uint CharacterId, string Account) : IGameMessage<GameMessageCharacterEnterWorld>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterEnterWorld;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteString16(Account);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterEnterWorld message)
        {
            var characterId = reader.ReadUInt32();
            var account = reader.ReadString16();

            message = new GameMessageCharacterEnterWorld(characterId, account);

            return !reader.Failed;
        }
    }
}
