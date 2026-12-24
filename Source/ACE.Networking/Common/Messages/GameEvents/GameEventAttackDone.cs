using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's attack is over.
    /// </summary>
    /// <param name="Error">None when it went well.</param>
    public readonly record struct GameEventAttackDone(WeenieError Error) : IGameEvent<GameEventAttackDone>
    {
        public static GameEventType EventType => GameEventType.AttackDone;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAttackDone message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventAttackDone(error);

            return !reader.Failed;
        }
    }
}
