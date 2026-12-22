using System;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAttackerNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAttackerNotification : GameEventMessage
    {
        public GameEventAttackerNotification(Session session, string defenderName, DamageType damageType, float percent, uint damage, bool criticalHit, AttackConditions attackConditions)
            : base(GameEventType.AttackerNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                defenderName,
                damageType,
                (double)percent,
                damage,
                criticalHit,
                attackConditions)))
        {
        }
    }
}
