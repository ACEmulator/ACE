using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Everyone that the player does not want to hear, sent when the character logs in and when the list changes.
    /// </summary>
    public readonly record struct GameEventSetSquelchDB(SquelchList Squelches) : IGameEvent<GameEventSetSquelchDB>
    {
        public static GameEventType EventType => GameEventType.SetSquelchDB;

        public void Write(ref MessageWriter writer)
        {
            Squelches.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventSetSquelchDB message)
        {
            var squelches = SquelchList.Read(ref reader);

            message = new GameEventSetSquelchDB(squelches);

            return !reader.Failed;
        }
    }
}
