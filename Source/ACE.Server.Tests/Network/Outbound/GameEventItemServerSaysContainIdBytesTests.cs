using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventItemServerSaysContainIdBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WorldObject itemToBeContained = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                WorldObject container = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002002u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.InventoryPutObjInContainer, Writer =>
                {
                    Writer.WriteGuid(itemToBeContained.Guid);
                    Writer.WriteGuid(container.Guid);
                    Writer.Write(itemToBeContained.PlacementPosition ?? 0);
                    Writer.Write((uint)itemToBeContained.ContainerType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WorldObject itemToBeContained = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                WorldObject container = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002002u);
                return new GameEventItemServerSaysContainId(session, itemToBeContained, container);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
