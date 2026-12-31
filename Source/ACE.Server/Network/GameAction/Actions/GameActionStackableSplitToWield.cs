
using ACE.Entity.Enum;

using StackableSplitToWieldMessage = ACE.Networking.Common.Messages.GameActions.GameActionStackableSplitToWield;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionStackableSplitToWield
    {
        [GameAction(GameActionType.StackableSplitToWield)]
        public static void Handle(Session session, in StackableSplitToWieldMessage message)
        {
            // Read in the applicable data.
            uint stackId    = message.StackId;
            var location    = (EquipMask)message.Location;
            int amount      = message.Amount;

            session.Player.HandleActionStackableSplitToWield(stackId, location, amount);
        }
    }
}
