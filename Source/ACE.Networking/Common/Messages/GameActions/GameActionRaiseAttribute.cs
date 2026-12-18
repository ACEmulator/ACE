using ACE.Entity.Enum.Properties;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Spends experience on an attribute.
    /// </summary>
    public readonly record struct GameActionRaiseAttribute(PropertyAttribute Attribute, uint Experience) : IGameAction<GameActionRaiseAttribute>
    {
        public static GameActionType ActionType => GameActionType.RaiseAttribute;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Attribute);
            writer.WriteUInt32(Experience);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRaiseAttribute message)
        {
            var attribute = (PropertyAttribute)reader.ReadUInt32();
            var experience = reader.ReadUInt32();

            message = new GameActionRaiseAttribute(attribute, experience);

            return !reader.Failed;
        }
    }
}
