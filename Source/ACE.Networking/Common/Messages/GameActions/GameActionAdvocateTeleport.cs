using ACE.Entity;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// An advocate teleports a character.<para />
    /// retail: CM_Advocate::Event_Teleport
    /// </summary>
    public readonly record struct GameActionAdvocateTeleport(string Target, WorldPosition Destination) : IGameAction<GameActionAdvocateTeleport>
    {
        public static GameActionType ActionType => GameActionType.AdvocateTeleport;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Target);
            writer.WritePosition(Destination);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAdvocateTeleport message)
        {
            var target = reader.ReadString16();
            var destination = reader.ReadPosition();

            message = new GameActionAdvocateTeleport(target, destination);

            return !reader.Failed;
        }
    }
}
