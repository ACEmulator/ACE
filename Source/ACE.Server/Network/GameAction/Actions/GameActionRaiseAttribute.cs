using ACE.Entity.Enum.Properties;

using RaiseAttributeMessage = ACE.Networking.Common.Messages.GameActions.GameActionRaiseAttribute;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRaiseAttribute
    {
        [GameAction(GameActionType.RaiseAttribute)]
        public static void Handle(Session session, in RaiseAttributeMessage message)
        {
            var attribute = message.Attribute;
            var xpSpent = message.Experience;

            session.Player.HandleActionRaiseAttribute(attribute, xpSpent);
        }
    }
}
