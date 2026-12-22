using System;
using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventAttackerNotificationBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string defenderName = "Text \u00FCx";
                DamageType damageType = (DamageType)5;
                float percent = 1.5f + 3;
                uint damage = 0x80001004u;
                bool criticalHit = false;
                AttackConditions attackConditions = (AttackConditions)9;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.AttackerNotification, Writer =>
                {
                    Writer.WriteString16L(defenderName);
                    Writer.Write((uint)damageType);
                    Writer.Write((double)percent);
                    Writer.Write(damage);
                    Writer.Write(Convert.ToUInt32(criticalHit));
                    Writer.Write((ulong)attackConditions);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string defenderName = "Text \u00FCx";
                DamageType damageType = (DamageType)5;
                float percent = 1.5f + 3;
                uint damage = 0x80001004u;
                bool criticalHit = false;
                AttackConditions attackConditions = (AttackConditions)9;
                return new GameEventAttackerNotification(session, defenderName, damageType, percent, damage, criticalHit, attackConditions);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
