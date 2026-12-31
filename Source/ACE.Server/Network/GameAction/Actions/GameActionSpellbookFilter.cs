using ACE.Entity.Enum;

using SpellbookFilterMessage = ACE.Networking.Common.Messages.GameActions.GameActionSpellbookFilter;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSpellbookFilter
    {
        [GameAction(GameActionType.SpellbookFilter)]
        public static void Handle(Session session, in SpellbookFilterMessage message)
        {
            var filters = message.Filters;

            session.Player.HandleSpellbookFilters(filters);
        }
    }
}
