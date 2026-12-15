using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Spends skill credits to train a skill.
    /// </summary>
    public readonly record struct GameActionTrainSkill(Skill Skill, int Credits) : IGameAction<GameActionTrainSkill>
    {
        public static GameActionType ActionType => GameActionType.TrainSkill;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Skill);
            writer.WriteInt32(Credits);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTrainSkill message)
        {
            var skill = (Skill)reader.ReadUInt32();
            var credits = reader.ReadInt32();

            message = new GameActionTrainSkill(skill, credits);

            return !reader.Failed;
        }
    }
}
