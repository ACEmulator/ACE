using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts an object or a spell into a slot of the shortcut bar.
    /// </summary>
    public readonly record struct GameActionAddShortCut(Shortcut Shortcut) : IGameAction<GameActionAddShortCut>
    {
        public static GameActionType ActionType => GameActionType.AddShortCut;

        public void Write(ref MessageWriter writer)
        {
            Shortcut.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddShortCut message)
        {
            var shortcut = Shortcut.Read(ref reader);

            message = new GameActionAddShortCut(shortcut);

            return !reader.Failed;
        }
    }
}
