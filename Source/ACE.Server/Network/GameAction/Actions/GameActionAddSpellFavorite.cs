
using AddSpellFavoriteMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddSpellFavorite;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddSpellFavorite
    {
        [GameAction(GameActionType.AddSpellFavorite)]
        public static void Handle(Session session, in AddSpellFavoriteMessage message)
        {
            uint spellId = message.SpellId;
            uint spellBarPositionId = message.Position;
            uint spellBarId = message.SpellBar;

            session.Player.HandleActionAddSpellFavorite(spellId, spellBarPositionId, spellBarId);
        }
    }
}
