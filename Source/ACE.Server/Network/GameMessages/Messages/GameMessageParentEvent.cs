using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;
using ACE.Networking.Common.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageParentEvent : GameMessage
    {
        public GameMessageParentEvent(WorldObject creature, WorldObject wieldedSelectableItem, ParentLocation? overriddenParentLocation = null, Placement? overriddenPlacement = null)
            : base(GameMessageOpcode.ParentEvent, GameMessageGroup.SmartboxQueue, 24)
        {
            Writer.WriteGuid(creature.Guid);
            Writer.WriteGuid(wieldedSelectableItem.Guid);
            Writer.Write((int)(overriddenParentLocation ?? wieldedSelectableItem.ParentLocation ?? ParentLocation.None));
            Writer.Write((int)(overriddenPlacement ?? wieldedSelectableItem.Placement ?? Placement.Default));
            Writer.Write(creature.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
            Writer.Write(wieldedSelectableItem.Sequences.GetNextSequence(SequenceType.ObjectPosition));
        }
    }
}
