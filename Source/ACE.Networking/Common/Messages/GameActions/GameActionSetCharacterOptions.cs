using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The settings of the player's character and the layout of its interface, for the server to keep. The client sends them when the player has changed them.
    /// </summary>
    public readonly record struct GameActionSetCharacterOptions(PlayerOptions Options) : IGameAction<GameActionSetCharacterOptions>
    {
        public static GameActionType ActionType => GameActionType.SetCharacterOptions;

        public void Write(ref MessageWriter writer)
        {
            Options.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetCharacterOptions message)
        {
            var options = PlayerOptions.Read(ref reader);

            message = new GameActionSetCharacterOptions(options);

            return !reader.Failed;
        }
    }
}
