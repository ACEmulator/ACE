namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to take the character out of the world, back to the character list.<para />
    /// retail: Proto_UI::LogOffCharacter
    /// </summary>
    public readonly record struct GameMessageCharacterLogOffRequest(uint CharacterId) : IGameMessage<GameMessageCharacterLogOffRequest>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterLogOff;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterLogOffRequest message)
        {
            var characterId = reader.ReadUInt32();

            message = new GameMessageCharacterLogOffRequest(characterId);

            return !reader.Failed;
        }
    }
}
