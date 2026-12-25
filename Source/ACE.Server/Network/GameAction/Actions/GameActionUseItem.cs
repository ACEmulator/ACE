using System;

using UseMessage = ACE.Networking.Common.Messages.GameActions.GameActionUse;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionUseItem
    {
        [GameAction(GameActionType.Use)]
        public static void Handle(Session session, in UseMessage message)
        {
            uint itemGuid = message.ObjectId;

            //Console.WriteLine($"{session.Player.Name}.GameAction 0x36 - Use({itemGuid:X8})");

            session.Player.HandleActionUseItem(itemGuid);
        }
    }
}
