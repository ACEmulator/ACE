using ACE.Server.Network.Structure;

using AddShortCutMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddShortCut;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddShortcut
    {
        [GameAction(GameActionType.AddShortCut)]
        public static void Handle(Session session, in AddShortCutMessage message)
        {
            var shortcut = new Shortcut
            {
                Index = message.Shortcut.Index,
                ObjectId = message.Shortcut.ObjectId,
                Spell = new LayeredSpell((ushort)message.Shortcut.SpellId, (ushort)(message.Shortcut.SpellId >> 16))
            };

            session.Player.HandleActionAddShortcut(shortcut);
        }
    }
}
