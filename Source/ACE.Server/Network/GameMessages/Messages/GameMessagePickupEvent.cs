using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePickupEvent;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePickupEvent : GameMessage
    {
        public GameMessagePickupEvent(WorldObject targetItem)
            : base(GameMessageOpcode.PickupEvent, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                targetItem.Guid.Full,
                targetItem.Sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance),
                targetItem.Sequences.GetNextSequenceValue(SequenceType.ObjectPosition))))
        {
        }
    }
}
