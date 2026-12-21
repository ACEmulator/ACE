namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A command of the friends list that came before the one that the game ended with.<para />
    /// retail: Proto_UI::SendFriendsCommand
    /// </summary>
    public readonly record struct GameMessageFriendsOld(uint Command, string CharacterName) : IGameMessage<GameMessageFriendsOld>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.FriendsOld;

        public static GameMessageGroup Queue => GameMessageGroup.ControlQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Command);
            writer.WriteString16(CharacterName);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageFriendsOld message)
        {
            var command = reader.ReadUInt32();
            var characterName = reader.ReadString16();

            message = new GameMessageFriendsOld(command, characterName);

            return !reader.Failed;
        }
    }
}
