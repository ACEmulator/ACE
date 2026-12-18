using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object is now held or worn by another, where everyone can see it.
    /// </summary>
    /// <param name="ParentId">The object that holds it.</param>
    /// <param name="ChildId">The object that is held.</param>
    /// <param name="Location">Where on the parent.</param>
    /// <param name="Placement">How the child is placed there.</param>
    /// <param name="ParentInstanceSequence">The number of the parent's life.</param>
    /// <param name="ChildPositionSequence">The number of this change among the child's changes of position.</param>
    public readonly record struct GameMessageParentEvent(
        uint ParentId,
        uint ChildId,
        ParentLocation Location,
        Placement Placement,
        ushort ParentInstanceSequence,
        ushort ChildPositionSequence) : IGameMessage<GameMessageParentEvent>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ParentEvent;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ParentId);
            writer.WriteUInt32(ChildId);
            writer.WriteUInt32((uint)Location);
            writer.WriteUInt32((uint)Placement);
            writer.WriteUInt16(ParentInstanceSequence);
            writer.WriteUInt16(ChildPositionSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageParentEvent message)
        {
            var parentId = reader.ReadUInt32();
            var childId = reader.ReadUInt32();
            var location = (ParentLocation)reader.ReadUInt32();
            var placement = (Placement)reader.ReadUInt32();
            var parentInstanceSequence = reader.ReadUInt16();
            var childPositionSequence = reader.ReadUInt16();

            message = new GameMessageParentEvent(parentId, childId, location, placement, parentInstanceSequence, childPositionSequence);

            return !reader.Failed;
        }
    }
}
