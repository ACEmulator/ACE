using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to make a new character.<para />
    /// retail: Proto_UI::SendCharGenResult
    /// </summary>
    /// <param name="Account">The account's name as the character list gave it.</param>
    public readonly record struct GameMessageCharacterCreate(string Account, CharacterGenerationResult Character) : IGameMessage<GameMessageCharacterCreate>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterCreate;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Account);
            Character.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterCreate message)
        {
            var account = reader.ReadString16();
            var character = CharacterGenerationResult.Read(ref reader);

            message = new GameMessageCharacterCreate(account, character);

            return !reader.Failed;
        }
    }
}
