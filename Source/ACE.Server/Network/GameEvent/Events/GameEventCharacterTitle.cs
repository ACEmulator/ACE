using System.Linq;

using ACE.Database.Models.Shard;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCharacterTitle;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCharacterTitle : GameEventMessage
    {
        public GameEventCharacterTitle(Session session)
            : base(GameEventType.CharacterTitle, GameMessageGroup.UIQueue, session, Build(session))
        {
        }

        private static byte[] Build(Session session)
        {
            var titles = session.Player.Character.GetTitles(session.Player.CharacterDatabaseLock);

            session.Player.NumCharacterTitles = titles.Count;

            return BuildEvent(session, new Definition(1, (ACE.Entity.Enum.CharacterTitle)(session.Player.CharacterTitleId ?? 0), titles.Select(t => t.TitleId).ToList()));
        }
    }
}
