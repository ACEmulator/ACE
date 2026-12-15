using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Spends experience on a skill.
    /// </summary>
    public readonly record struct GameActionRaiseSkill(Skill Skill, uint Experience) : IGameAction<GameActionRaiseSkill>
    {
        public static GameActionType ActionType => GameActionType.RaiseSkill;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32(Experience);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRaiseSkill message)
        {
            var skill = (Skill)reader.ReadUInt32();
            var experience = reader.ReadUInt32();

            message = new GameActionRaiseSkill(skill, experience);

            return !reader.Failed;
        }
    }
}
