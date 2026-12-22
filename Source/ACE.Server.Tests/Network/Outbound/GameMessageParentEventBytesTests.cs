using ACE.Entity.Enum;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageParentEventBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject creature = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                WorldObject wieldedSelectableItem = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                ParentLocation? overriddenParentLocation = (ParentLocation)5;
                Placement? overriddenPlacement = (Placement)6;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.ParentEvent, Writer =>
                {
                    Writer.WriteGuid(creature.Guid);
                    Writer.WriteGuid(wieldedSelectableItem.Guid);
                    Writer.Write((int)(overriddenParentLocation ?? wieldedSelectableItem.ParentLocation ?? ParentLocation.None));
                    Writer.Write((int)(overriddenPlacement ?? wieldedSelectableItem.Placement ?? Placement.Default));
                    Writer.Write(creature.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                    Writer.Write(wieldedSelectableItem.Sequences.GetNextSequence(SequenceType.ObjectPosition));
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject creature = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                WorldObject wieldedSelectableItem = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002001u);
                ParentLocation? overriddenParentLocation = (ParentLocation)5;
                Placement? overriddenPlacement = (Placement)6;
                return new GameMessageParentEvent(creature, wieldedSelectableItem, overriddenParentLocation, overriddenPlacement);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
