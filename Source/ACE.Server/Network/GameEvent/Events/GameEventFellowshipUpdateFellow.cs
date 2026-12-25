using ACE.Entity.Enum;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipUpdateFellow;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipUpdateFellow : GameEventMessage
    {
        public GameEventFellowshipUpdateFellow(Session session, Player player, bool shareLoot, FellowUpdateType fellowUpdateType = FellowUpdateType.Full)
            : base(GameEventType.FellowshipUpdateFellow, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(player.ToFellow(shareLoot ? 2u : 0u), fellowUpdateType)))
        {
        }
    }
}
