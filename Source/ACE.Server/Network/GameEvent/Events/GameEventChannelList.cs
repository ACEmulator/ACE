using System.Linq;

using ACE.Entity.Enum;
using ACE.Server.Managers;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventChannelList;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventChannelList : GameEventMessage
    {
        public GameEventChannelList(Session session, Channel chatChannel)
            : base(GameEventType.ChannelList, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(PlayerManager.GetAllOnline().Where(p => (p.ChannelsActive ?? 0).HasFlag(chatChannel)).Select(p => p.Name).ToList())))
        {
        }
    }
}
