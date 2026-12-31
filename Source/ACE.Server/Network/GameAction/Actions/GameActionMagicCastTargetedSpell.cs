using CastTargetedSpellMessage = ACE.Networking.Common.Messages.GameActions.GameActionCastTargetedSpell;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionMagicCastTargetedSpell
    {
        [GameAction(GameActionType.CastTargetedSpell)]
        public static void Handle(Session session, in CastTargetedSpellMessage message)
        {
            var targetGuid = message.TargetId;
            var spellId = message.SpellId;

            session.Player.HandleActionCastTargetedSpell(targetGuid, spellId);
        }
    }
}
