namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to take back the deletion of a character.<para />
    /// The retail client sends both texts empty when a player restores a character of their own.<para />
    /// retail: Proto_UI::SendAdminRestoreCharacter, CPlayerSystem::RestoreCharacter
    /// </summary>
    /// <param name="Name">The name to restore the character under, for an admin.</param>
    /// <param name="Account">The account to restore the character to, for an admin.</param>
    public readonly record struct GameMessageCharacterRestore(uint CharacterId, string Name, string Account) : IGameMessage<GameMessageCharacterRestore>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterRestore;

        public static GameMessageGroup Queue => GameMessageGroup.ControlQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            writer.WriteString16(Name);
            writer.WriteString16(Account);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterRestore message)
        {
            var characterId = reader.ReadUInt32();
            var name = reader.ReadString16();
            var account = reader.ReadString16();

            message = new GameMessageCharacterRestore(characterId, name, account);

            return !reader.Failed;
        }
    }
}
