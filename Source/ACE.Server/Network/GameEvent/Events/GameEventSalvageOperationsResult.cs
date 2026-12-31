using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventSalvageOperationsResult;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventSalvageOperationsResult : GameEventMessage
    {
        public GameEventSalvageOperationsResult(Session session, Skill skill, List<SalvageMessage> messages)
            : base(GameEventType.SalvageOperationsResult, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                skill,
                null,       // not salvagable item guid list?
                messages.ConvertAll(m => new SalvageResult(m).ToDefinition()),
                skill == Skill.Salvaging ? session.Player.AugmentationBonusSalvage * 25 : 0)))
        {
        }
    }
}
