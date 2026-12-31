using System;

using SetHooksVisibilityMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetHooksVisibility;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Modify whether house hooks are visible, /house hooks on/off
    /// </summary>
    public static class GameActionHouseSetHooksVisibility
    {
        [GameAction(GameActionType.SetHooksVisibility)]
        public static void Handle(Session session, in SetHooksVisibilityMessage message)
        {
            //Console.WriteLine("Received 0x266 - House - SetHooksVisibility");

            var visible = message.Visible;

            session.Player.HandleActionSetHooksVisible(visible);
        }
    }
}
