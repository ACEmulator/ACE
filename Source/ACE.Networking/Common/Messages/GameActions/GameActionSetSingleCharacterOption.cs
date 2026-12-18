using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Changes one of the character's options.
    /// </summary>
    public readonly record struct GameActionSetSingleCharacterOption(CharacterOption Option, bool Value) : IGameAction<GameActionSetSingleCharacterOption>
    {
        public static GameActionType ActionType => GameActionType.SetSingleCharacterOption;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Option);
            writer.WriteUInt32((uint)(Value ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetSingleCharacterOption message)
        {
            var option = (CharacterOption)reader.ReadUInt32();
            var value = reader.ReadUInt32() != 0;

            message = new GameActionSetSingleCharacterOption(option, value);

            return !reader.Failed;
        }
    }
}
