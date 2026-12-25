using System;

using QueryLordMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryLord;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Gets slumlord info, sent after getting a failed house transaction
    /// </summary>
    public static class GameActionHouseQueryLord
    {
        [GameAction(GameActionType.QueryLord)]
        public static void Handle(Session session, in QueryLordMessage message)
        {
            //Console.WriteLine("Received 0x258 - House - QueryLord");

            var lord = message.LordId;    // slumlord ID to request info for
        }
    }
}
