
using RemoveSpellFavoriteMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveSpellFavorite;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveSpellFavorite
    {
        [GameAction(GameActionType.RemoveSpellFavorite)]
        public static void Handle(Session session, in RemoveSpellFavoriteMessage message)
        {
            uint spellId = message.SpellId;
            uint spellBarId = message.SpellBar;

            session.Player.HandleActionRemoveSpellFavorite(spellId, spellBarId);
        }
    }
}
