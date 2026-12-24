using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The fellowship of the player's character: its members and its settings.<para />
    /// retail: Fellowship::Pack, Fellowship::UnPack
    /// </summary>
    /// <param name="EvenShare">Whether experience is shared in equal parts.</param>
    /// <param name="IsOpen">Whether any member may recruit.</param>
    public readonly record struct GameEventFellowshipFullUpdate(
        IReadOnlyList<Fellow> Fellows,
        string Name,
        uint LeaderId,
        bool ShareExperience,
        bool EvenShare,
        bool IsOpen,
        bool IsLocked,
        IReadOnlyList<DepartedFellow> Departed,
        IReadOnlyList<FellowshipLock> Locks) : IGameEvent<GameEventFellowshipFullUpdate>
    {
        public static GameEventType EventType => GameEventType.FellowshipFullUpdate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteTable(Fellows, 16);
            writer.WriteString16(Name);
            writer.WriteUInt32(LeaderId);
            writer.WriteUInt32((uint)(ShareExperience ? 1 : 0));
            writer.WriteUInt32((uint)(EvenShare ? 1 : 0));
            writer.WriteUInt32((uint)(IsOpen ? 1 : 0));
            writer.WriteUInt32((uint)(IsLocked ? 1 : 0));
            writer.WriteTable(Departed, 32);
            writer.WriteTable(Locks, 32);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipFullUpdate message)
        {
            var fellows = reader.ReadTable<Fellow>();
            var name = reader.ReadString16();
            var leaderId = reader.ReadUInt32();
            var shareExperience = reader.ReadUInt32() != 0;
            var evenShare = reader.ReadUInt32() != 0;
            var isOpen = reader.ReadUInt32() != 0;
            var isLocked = reader.ReadUInt32() != 0;
            var departed = reader.ReadTable<DepartedFellow>();
            var locks = reader.ReadTable<FellowshipLock>();

            message = new GameEventFellowshipFullUpdate(fellows, name, leaderId, shareExperience, evenShare, isOpen, isLocked, departed, locks);

            return !reader.Failed;
        }
    }
}
