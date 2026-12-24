using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What a salvaging gave.<para />
    /// retail: SalvageOperationsResultData::Pack, SalvageOperationsResultData::UnPack
    /// </summary>
    /// <param name="NotSalvageable">The things that could not be salvaged.</param>
    /// <param name="AugmentationBonus">What the character's augmentations added, in percent.</param>
    public readonly record struct GameEventSalvageOperationsResult(
        Skill SkillUsed,
        IReadOnlyList<uint> NotSalvageable,
        IReadOnlyList<SalvageResult> Results,
        int AugmentationBonus) : IGameEvent<GameEventSalvageOperationsResult>
    {
        public static GameEventType EventType => GameEventType.SalvageOperationsResult;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)SkillUsed);
            writer.WriteUInt32List(NotSalvageable);
            writer.WriteList(Results);
            writer.WriteInt32(AugmentationBonus);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventSalvageOperationsResult message)
        {
            var skillUsed = (Skill)reader.ReadUInt32();
            var notSalvageable = reader.ReadUInt32List();
            var results = reader.ReadList<SalvageResult>();
            var augmentationBonus = reader.ReadInt32();

            message = new GameEventSalvageOperationsResult(skillUsed, notSalvageable, results, augmentationBonus);

            return !reader.Failed;
        }
    }
}
