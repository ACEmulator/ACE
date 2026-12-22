using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventQueryItemManaResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventQueryItemManaResponse : GameEventMessage
    {
        public GameEventQueryItemManaResponse(Session session, uint target, float mana, uint success)
            : base(GameEventType.QueryItemManaResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(target, mana, success != 0)))
        {
        }
    }
}
