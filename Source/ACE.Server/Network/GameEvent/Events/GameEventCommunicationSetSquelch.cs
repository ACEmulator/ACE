using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventSetSquelchDB;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventSetSquelchDB : GameEventMessage
    {
        public GameEventSetSquelchDB(Session session, SquelchDB db)
            : base(GameEventType.SetSquelchDB, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(db.ToDefinition())))
        {
        }
    }
}
