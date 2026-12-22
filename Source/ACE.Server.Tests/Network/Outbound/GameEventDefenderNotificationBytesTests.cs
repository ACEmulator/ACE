using System;
using ACE.Entity.Enum;
using ACE.Server.Network.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventDefenderNotificationBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string attackerName = "Text \u00FCx";
                DamageType damageType = (DamageType)5;
                float percent = 1.5f + 3;
                uint damage = 0x80001004u;
                DamageLocation damageLocation = (DamageLocation)8;
                bool criticalHit = true;
                AttackConditions attackConditions = (AttackConditions)10;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.DefenderNotification, Writer =>
                {
                    Writer.WriteString16L(attackerName);
                    Writer.Write((uint)damageType);
                    Writer.Write((double)percent);
                    Writer.Write(damage);
                    Writer.Write((uint)damageLocation);
                    Writer.Write(Convert.ToUInt32(criticalHit));
                    Writer.Write((ulong)attackConditions);
                    Writer.Align();
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string attackerName = "Text \u00FCx";
                DamageType damageType = (DamageType)5;
                float percent = 1.5f + 3;
                uint damage = 0x80001004u;
                DamageLocation damageLocation = (DamageLocation)8;
                bool criticalHit = true;
                AttackConditions attackConditions = (AttackConditions)10;
                return new GameEventDefenderNotification(session, attackerName, damageType, percent, damage, damageLocation, criticalHit, attackConditions);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
