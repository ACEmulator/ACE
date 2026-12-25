using System.Linq;

using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipFullUpdate;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipFullUpdate : GameEventMessage
    {
        // TODO: shareLoot - if 0 then noSharePhatLoot, if 16(0x0010) then sharePhatLoot
        private const uint ShareLoot = 0x10;

        public GameEventFellowshipFullUpdate(Session session)
            : base(GameEventType.FellowshipFullUpdate, GameMessageGroup.UIQueue, session, Build(session))
        {
        }

        public void WriteFellow(Player fellow)
        {
            Writer.WriteDefinition(fellow.ToFellow(ShareLoot));
        }

        private static byte[] Build(Session session)
        {
            var fellowship = session.Player.Fellowship;

            if (fellowship == null)
                return BuildEmptyEvent(session, GameEventType.FellowshipFullUpdate);

            return BuildEvent(session, new Definition(
                fellowship.GetFellowshipMembers().ToTable(16, (_, fellow) => fellow.ToFellow(ShareLoot)),
                fellowship.FellowshipName,
                fellowship.FellowshipLeaderGuid,
                fellowship.ShareXP,
                fellowship.EvenShare,
                fellowship.Open,
                fellowship.IsLocked,
                fellowship.DepartedMembers.ToTable(32, (characterId, time) => new DepartedFellow(characterId, time)),
                fellowship.FellowshipLocks.Select(l => l.Value.ToDefinition(l.Key)).ToList()));
        }
    }
}
