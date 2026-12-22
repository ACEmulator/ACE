using ACE.Server.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventSetTurbineChatChannels;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventSetTurbineChatChannels : GameEventMessage
    {
        public GameEventSetTurbineChatChannels(Session session, uint allegiance = 0, uint society = 0)
            : base(GameEventType.SetTurbineChatChannels, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                allegiance,
                TurbineChatChannel.General,
                TurbineChatChannel.Trade,
                TurbineChatChannel.LFG,
                TurbineChatChannel.Roleplay,
                TurbineChatChannel.Olthoi,
                society,
                TurbineChatChannel.SocietyCelestialHand,
                TurbineChatChannel.SocietyEldrytchWeb,
                TurbineChatChannel.SocietyRadiantBlood)))
        {
        }
    }
}
