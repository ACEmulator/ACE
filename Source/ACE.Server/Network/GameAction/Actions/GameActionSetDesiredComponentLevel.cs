using SetDesiredComponentLevelMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetDesiredComponentLevel;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Handles the spell 'Components' tab for /fillcomps
    /// </summary>
    public static class GameActionSetDesiredComponentLevel
    {
        [GameAction(GameActionType.SetDesiredComponentLevel)]
        public static void Handle(Session session, in SetDesiredComponentLevelMessage message)
        {
            uint component_wcid = message.ComponentClassId;
            uint amount = message.Amount;

            session.Player.HandleSetDesiredComponentLevel(component_wcid, amount);
        }
    }
}
