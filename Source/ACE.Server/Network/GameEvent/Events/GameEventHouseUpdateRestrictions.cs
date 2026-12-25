using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventHouseUpdateRestrictions;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventHouseUpdateRestrictions : GameEventMessage
    {
        public GameEventHouseUpdateRestrictions(Session session, WorldObject obj, RestrictionDB restrictions)
            : base(GameEventType.HouseUpdateRestrictions, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                obj.Sequences.GetNextSequence(SequenceType.UpdateRestrictionDB)[0],
                obj.Guid.Full,      // The object restrictions are being updated for
                restrictions.ToDefinition())))
        {
        }
    }
}
