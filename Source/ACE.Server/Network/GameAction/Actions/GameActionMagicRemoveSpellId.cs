
using RemoveSpellC2SMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveSpellC2S;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionMagicRemoveSpellId
    {
        [GameAction(GameActionType.RemoveSpellC2S)]
        public static void Handle(Session session, in RemoveSpellC2SMessage message)
        {
            uint spellId = message.SpellId;

            session.Player.HandleActionMagicRemoveSpellId(spellId);
        }
    }
}
