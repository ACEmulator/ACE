using ACE.Entity.Enum;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageParentEvent;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageParentEvent : GameMessage
    {
        public GameMessageParentEvent(WorldObject creature, WorldObject wieldedSelectableItem, ParentLocation? overriddenParentLocation = null, Placement? overriddenPlacement = null)
            : base(GameMessageOpcode.ParentEvent, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                creature.Guid.Full,
                wieldedSelectableItem.Guid.Full,
                overriddenParentLocation ?? wieldedSelectableItem.ParentLocation ?? ParentLocation.None,
                overriddenPlacement ?? wieldedSelectableItem.Placement ?? Placement.Default,
                creature.Sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance),
                wieldedSelectableItem.Sequences.GetNextSequenceValue(SequenceType.ObjectPosition))))
        {
        }
    }
}
