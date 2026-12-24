namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to delete a character.<para />
    /// retail: Proto_UI::SendDeleteCharacter
    /// </summary>
    /// <param name="Account">The account's name as the character list gave it.</param>
    /// <param name="Slot">The character's place in the character list, from 0.</param>
    public readonly record struct GameMessageCharacterDeleteRequest(string Account, uint Slot) : IGameMessage<GameMessageCharacterDeleteRequest>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterDelete;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Account);
            writer.WriteUInt32(Slot);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterDeleteRequest message)
        {
            var account = reader.ReadString16();
            var slot = reader.ReadUInt32();

            message = new GameMessageCharacterDeleteRequest(account, slot);

            return !reader.Failed;
        }
    }
}
