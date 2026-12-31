using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventChannelIndex;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventChannelIndex : GameEventMessage
    {
        // TODO: this probably could be done better but I'm not sure if there's a point, it's not like the client out of the box supports making up new channels
        private static readonly string[] adminChannels = { "Abuse", "Admin", "Audit", "Av1", "Av2", "Av3", "Sentinel", "Help" };
        private static readonly string[] sentinelChannels = { "Abuse", "Audit", "Av1", "Av2", "Av3", "Sentinel", "Help" };
        private static readonly string[] advocateChannels = { "Abuse", "Av1", "Av2", "Av3", "Help" };

        public GameEventChannelIndex(Session session)
            : base(GameEventType.ChannelIndex, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(GetChannels(session))))
        {
        }

        private static string[] GetChannels(Session session)
        {
            if (session.Player.IsAdmin)
                return adminChannels;

            if (session.Player.IsArch || session.Player.IsSentinel)
                return sentinelChannels;

            if (session.Player.IsAdvocate)
                return advocateChannels;

            return Array.Empty<string>();
        }
    }
}
