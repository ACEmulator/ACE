using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Spends experience on a vital.
    /// </summary>
    public readonly record struct GameActionRaiseVital(PropertyAttribute2nd Vital, uint Experience) : IGameAction<GameActionRaiseVital>
    {
        public static GameActionType ActionType => GameActionType.RaiseVital;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Vital);
            writer.WriteUInt32(Experience);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRaiseVital message)
        {
            var vital = (PropertyAttribute2nd)reader.ReadUInt32();
            var experience = reader.ReadUInt32();

            message = new GameActionRaiseVital(vital, experience);

            return !reader.Failed;
        }
    }
}
