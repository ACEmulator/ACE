using System.Collections.Generic;

using CreateTinkeringToolMessage = ACE.Networking.Common.Messages.GameActions.GameActionCreateTinkeringTool;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionCreateTinkeringTool
    {
        [GameAction(GameActionType.CreateTinkeringTool)]
        public static void Handle(Session session, in CreateTinkeringToolMessage message)
        {
            session.Player.HandleSalvaging(message.ToolId, new List<uint>(message.Items));
        }
    }
}
