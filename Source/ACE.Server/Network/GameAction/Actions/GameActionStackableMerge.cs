
using StackableMergeMessage = ACE.Networking.Common.Messages.GameActions.GameActionStackableMerge;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// This method processes the Game Action (F7B1) Inventory_StackableMerge (0x0054) and calls
    /// the HandleActionStackableMerge method on the player object. Og II
    /// </summary>
    public static class GameActionStackableMerge
    {
        [GameAction(GameActionType.StackableMerge)]
        public static void Handle(Session session, in StackableMergeMessage message)
        {
            uint mergeFromGuid = message.FromId;
            uint mergeToGuid = message.ToId;
            int amount = message.Amount;

            session.Player.HandleActionStackableMerge(mergeFromGuid, mergeToGuid, amount);
        }
    }
}
