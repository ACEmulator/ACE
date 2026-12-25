using System;
using ACE.Entity.Enum;
using ACE.Server.Network.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventDefenderNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventDefenderNotification : GameEventMessage
    {
        public GameEventDefenderNotification(Session session, string attackerName, DamageType damageType, float percent, uint damage, DamageLocation damageLocation, bool criticalHit, AttackConditions attackConditions)
            : base(GameEventType.DefenderNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                attackerName,
                damageType,
                (double)percent,
                damage,
                (ACE.Networking.Common.Messages.DamageLocation)(uint)damageLocation,
                criticalHit,
                attackConditions)))
        {
        }
    }
}
