using CastUntargetedSpellMessage = ACE.Networking.Common.Messages.GameActions.GameActionCastUntargetedSpell;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionMagicCastUnTargetedSpell
    {
        [GameAction(GameActionType.CastUntargetedSpell)]
        public static void Handle(Session session, in CastUntargetedSpellMessage message)
        {
            var spellId = message.SpellId;

            session.Player.HandleActionMagicCastUnTargetedSpell(spellId);
        }
    }
}
