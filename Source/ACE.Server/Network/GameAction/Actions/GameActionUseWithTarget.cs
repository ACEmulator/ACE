using System;

using UseWithTargetMessage = ACE.Networking.Common.Messages.GameActions.GameActionUseWithTarget;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionUseWithTarget
    {
        [GameAction(GameActionType.UseWithTarget)]
        public static void Handle(Session session, in UseWithTargetMessage message)
        {
            uint sourceObjectGuid = message.SourceId;
            uint targetObjectGuid = message.TargetId;

            //Console.WriteLine($"{session.Player.Name}.UseWithTarget({sourceObjectGuid:X8}, {targetObjectGuid:X8})");

            session.Player.HandleActionUseWithTarget(sourceObjectGuid, targetObjectGuid);
        }
    }
}
