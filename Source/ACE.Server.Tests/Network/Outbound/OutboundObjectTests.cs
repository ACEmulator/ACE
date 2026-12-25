using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

namespace ACE.Server.Tests.Network.Outbound
{
    /// <summary>
    /// The messages that describe a world object, and those with a movement.
    /// </summary>
    [TestClass]
    public class OutboundObjectTests
    {
        [TestMethod]
        [DataRow(0, false, false)]      // few properties
        [DataRow(1, false, false)]      // an item in a pack
        [DataRow(1, true, true)]
        [DataRow(2, false, false)]      // held by a player
        [DataRow(3, false, false)]      // in the world
        [DataRow(3, true, true)]
        public void CreateAndUpdateObject_TheSameBytesAsBefore(int kind, bool adminvision, bool changenodraw)
        {
            var expected = OutboundBytes.Message(GameMessageOpcode.ObjectCreate, writer => OldObjectStatements.WriteCreateObject(writer, NewThing(kind), false, adminvision, changenodraw));

            OutboundBytes.Same(expected, new GameMessageCreateObject(NewThing(kind), adminvision, changenodraw));

            expected = OutboundBytes.Message(GameMessageOpcode.UpdateObject, writer => OldObjectStatements.WriteCreateObject(writer, NewThing(kind), false, adminvision, changenodraw));

            OutboundBytes.Same(expected, new GameMessageUpdateObject(NewThing(kind), adminvision, changenodraw));
        }

        [TestMethod]
        public void ObjDescEvent_TheSameBytesAsBefore()
        {
            var expected = OutboundBytes.Message(GameMessageOpcode.ObjDescEvent, writer =>
            {
                var wo = NewThing(1);

                writer.WriteGuid(wo.Guid);
                OldObjectStatements.WriteAppearance(writer, wo);
                writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                writer.Write(wo.Sequences.GetNextSequence(SequenceType.ObjectVisualDesc));
            });

            var thing = NewThing(1);

            OutboundBytes.Same(expected, new GameMessageObjDescEvent(thing));
            Assert.AreEqual(1, thing.Sequences.GetCurrentSequenceValue(SequenceType.ObjectVisualDesc));
        }

        /// <summary>
        /// The server no longer calls these, but a mod can.
        /// </summary>
        [TestMethod]
        public void SerializeMethods_TheSameBytesAsBefore()
        {
            void Same(Action<BinaryWriter, WorldObject> old, Action<BinaryWriter, WorldObject> now)
            {
                var expected = OutboundBytes.Message(GameMessageOpcode.None, writer => old(writer, NewThing(3)));
                var actual = OutboundBytes.Message(GameMessageOpcode.None, writer => now(writer, NewThing(3)));

                Assert.AreEqual(Convert.ToHexString(expected), Convert.ToHexString(actual));
            }

            Same((writer, wo) => OldObjectStatements.WriteCreateObject(writer, wo), (writer, wo) => wo.SerializeCreateObject(writer));
            Same((writer, wo) => OldObjectStatements.WriteCreateObject(writer, wo, false, true, true), (writer, wo) => wo.SerializeUpdateObject(writer, true, true));
            Same((writer, wo) => OldObjectStatements.WriteCreateObject(writer, wo, true), (writer, wo) => wo.SerializeGameDataOnly(writer));
            Same((writer, wo) =>
            {
                writer.WriteGuid(wo.Guid);
                OldObjectStatements.WriteAppearance(writer, wo);
                writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                writer.Write(wo.Sequences.GetNextSequence(SequenceType.ObjectVisualDesc));
            }, (writer, wo) => wo.SerializeUpdateModelData(writer));
        }

        [TestMethod]
        [DataRow(MovementType.Invalid)]
        [DataRow(MovementType.MoveToObject)]
        [DataRow(MovementType.MoveToPosition)]
        [DataRow(MovementType.TurnToObject)]
        [DataRow(MovementType.TurnToHeading)]
        public void UpdateMotion_TheSameBytesAsBefore(MovementType type)
        {
            foreach (var motion in NewMotions(type))
            {
                var expected = OutboundBytes.Message(GameMessageOpcode.Motion, writer =>
                {
                    var wo = NewMover(motion);

                    writer.WriteGuid(wo.Guid);
                    writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                    writer.Write(new MovementData(wo, motion));
                });

                OutboundBytes.Same(expected, new GameMessageUpdateMotion(NewMover(motion), motion));

                var mover = NewMover(motion);
                OutboundBytes.Same(expected, new GameMessageUpdateMotion(mover, new MovementData(mover, motion)));
            }
        }

        [TestMethod]
        public void ApproachVendor_TheSameBytesAsBefore()
        {
            var session = OutboundBytes.NewSession();
            var vendor = NewVendor();

            var expected = OutboundBytes.Event(session, GameEventType.ApproachVendor, writer =>
            {
                writer.Write(vendor.Guid.Full);
                writer.Write((uint)vendor.MerchandiseItemTypes);
                writer.Write((uint)vendor.MerchandiseMinValue);
                writer.Write((uint)vendor.MerchandiseMaxValue);
                writer.Write(1u);
                writer.Write((float)vendor.BuyPrice);
                writer.Write((float)vendor.SellPrice);
                writer.Write(0u);
                writer.Write(0);
                writer.WriteString16L(string.Empty);
                writer.Write(4);

                vendor.forEachItem(item =>
                {
                    var stackSize = item.VendorShopCreateListStackSize ?? item.StackSize ?? 1;

                    writer.Write(stackSize & 0xFFFFFF | -1 << 24);
                    OldObjectStatements.WriteCreateObject(writer, item, gamedataonly: true);
                });

                writer.Align();
            });

            session.GameEventSequence--;

            OutboundBytes.Same(expected, new GameEventApproachVendor(session, vendor, 5));
        }

        private static WorldObject NewThing(int kind)
        {
            var wo = OutboundBytes.NewObject<GenericObject>(0x80002000u + (uint)kind);

            OutboundBytes.SetMember(wo, "Children", new List<HeldItem>());
            OutboundBytes.Place(wo, null);

            wo.Biota.WeenieClassId = 20631;
            wo.IconId = 0x06001234;

            if (kind == 0)
                return wo;

            // two ids in the range that has four bytes now, and one of two bytes
            wo.IconId = 0x06004567;
            wo.IconOverlayId = 0x06007FFF;
            wo.IconUnderlayId = 0x06003FFF;

            wo.ItemType = ItemType.MissileWeapon;
            wo.SetProperty(PropertyString.PluralName, "Things");
            wo.ItemCapacity = 24;
            wo.ContainerCapacity = 7;
            wo.AmmoType = AmmoType.Arrow;
            wo.ItemUseable = Usable.Contained;
            wo.UseRadius = 1.5f;
            wo.TargetType = ItemType.Creature;
            wo.UiEffects = UiEffects.Magical;
            wo.CombatUse = CombatUse.Missile;
            wo.Structure = 5;
            wo.MaxStructure = 50;
            wo.MaxStackSize = 100;
            wo.ValidLocations = EquipMask.MissileWeapon;
            wo.ClothingPriority = CoverageMask.Head;
            wo.RadarColor = RadarColor.Gold;
            wo.RadarBehavior = RadarBehavior.ShowAlways;
            wo.EncumbranceVal = 321;
            wo.SpellDID = 2054;
            wo.MonarchId = 0x50000001;
            wo.MaterialType = MaterialType.Gold;
            wo.CooldownId = 12;
            wo.CooldownDuration = 30;

            wo.SetupTableId = 0x02000001;
            wo.MotionTableId = 0x09000001;
            wo.SoundTableId = 0x20000001;
            wo.PhysicsTableId = 0x34000004;
            wo.ObjScale = 1.25f;
            wo.Friction = 0.5f;
            wo.Elasticity = 0.25f;
            wo.Translucency = 0.75f;

            wo.Biota.PropertiesPalette = new List<PropertiesPalette>
            {
                new PropertiesPalette { SubPaletteId = 0x04001234, Offset = 24, Length = 8 },
                new PropertiesPalette { SubPaletteId = 0x04005678, Offset = 0, Length = 24 },
            };
            wo.PaletteBaseId = 0x0400007E;
            wo.Biota.PropertiesTextureMap = new List<PropertiesTextureMap> { new PropertiesTextureMap { PartIndex = 16, OldTexture = 0x05001000, NewTexture = 0x05004001 } };
            wo.Biota.PropertiesAnimPart = new List<PropertiesAnimPart> { new PropertiesAnimPart { Index = 16, AnimationId = 0x01004D8E }, new PropertiesAnimPart { Index = 3, AnimationId = 0x01000055 } };

            for (var i = 0; i < 3; i++)
                wo.Sequences.GetNextSequenceValue(SequenceType.ObjectPosition);

            switch (kind)
            {
                case 1:
                    wo.ContainerId = 0x50000ABC;
                    break;

                case 2:
                    wo.WielderId = 0x50000ABC;
                    wo.CurrentWieldedLocation = EquipMask.MissileWeapon;
                    wo.ParentLocation = ParentLocation.LeftHand;
                    break;

                case 3:
                    OutboundBytes.Place(wo, new Position(0xA9B40021, new Vector3(84.5f, 7.25f, 94.005f), new Quaternion(0f, 0.5f, 0.5f, 0.7f)));
                    wo.Children.Add(new HeldItem(0x80001111, 1, EquipMask.MeleeWeapon));
                    wo.Children.Add(new HeldItem(0x80002222, 3, EquipMask.Shield));
                    wo.CurrentMotionState = new Motion(MotionStance.HandCombat, MotionCommand.WalkForward, 1.5f);
                    break;
            }

            return wo;
        }

        private static WorldObject NewMover(Motion motion)
        {
            var wo = OutboundBytes.NewObject<GenericObject>(0x80002000u);

            wo.Sequences.GetNextSequenceValue(SequenceType.ObjectInstance);

            // an action takes its number from the object that it names
            if (motion.MotionState.Commands != null)
                for (var i = 0; i < motion.MotionState.Commands.Count; i++)
                    motion.MotionState.Commands[i] = new MotionItem(wo, motion.MotionState.Commands[i].MotionCommand, motion.MotionState.Commands[i].Speed);

            return wo;
        }

        private static IEnumerable<Motion> NewMotions(MovementType type)
        {
            if (type != MovementType.Invalid)
            {
                yield return new Motion(MotionStance.HandCombat)
                {
                    MovementType = type,
                    TargetGuid = new ObjectGuid(0x50000001),
                    Position = new Position(0xA9B40021, new Vector3(84.5f, 7.25f, 94.005f), Quaternion.Identity),
                    DesiredHeading = 123.5f,
                    RunRate = 2.5f,
                    MoveToParameters = new MoveToParameters { MovementParameters = MovementParams.CanRun | MovementParams.MoveTowards, DistanceToObject = 0.6f, MinDistance = 0.1f, FailDistance = 99f, Speed = 1.1f, WalkRunThreshold = 15f, DesiredHeading = 45f },
                };

                yield break;
            }

            yield return new Motion(MotionStance.NonCombat);
            yield return new Motion(MotionStance.Invalid, MotionCommand.WalkForward, 1.5f);
            yield return new Motion(MotionStance.NonCombat, MotionCommand.RunForward, 2.5f) { IsAutonomous = true };

            var all = new Motion(MotionStance.SwordCombat, MotionCommand.WalkForward, 0.5f) { TargetGuid = new ObjectGuid(0x50000001), MotionFlags = MotionFlags.StickToObject | MotionFlags.StandingLongJump };
            all.MotionState.SidestepCommand = MotionCommand.SideStepRight;
            all.MotionState.SidestepSpeed = 1.2f;
            all.MotionState.TurnCommand = MotionCommand.TurnLeft;
            all.MotionState.TurnSpeed = 0.7f;
            all.MotionState.Commands = new List<MotionItem> { new MotionItem(null, MotionCommand.Twitch1, 0.8f), new MotionItem(null, MotionCommand.ThrustMed, 1.1f) };
            yield return all;
        }

        private static Vendor NewVendor()
        {
            var vendor = OutboundBytes.NewObject<Vendor>(0x70001000);

            OutboundBytes.SetMember(vendor, "DefaultItemsForSale", new Dictionary<ObjectGuid, WorldObject>());
            OutboundBytes.SetMember(vendor, "UniqueItemsForSale", new Dictionary<ObjectGuid, WorldObject>());

            vendor.SetProperty(PropertyInt.MerchandiseItemTypes, 0x1234);
            vendor.SetProperty(PropertyInt.MerchandiseMinValue, 1);
            vendor.SetProperty(PropertyInt.MerchandiseMaxValue, 100000);
            vendor.SetProperty(PropertyBool.DealMagicalItems, true);
            vendor.SetProperty(PropertyFloat.BuyPrice, 0.9);
            vendor.SetProperty(PropertyFloat.SellPrice, 1.4);

            // an unlimited supply, a number, the thing's own stack, and a number of more than 24 bits
            var amounts = new int?[] { -1, 5, null, 0x01FFFFFF };

            for (var i = 0; i < amounts.Length; i++)
            {
                var item = NewThing(i % 3);
                item.VendorShopCreateListStackSize = amounts[i];

                (i == 2 ? vendor.UniqueItemsForSale : vendor.DefaultItemsForSale).Add(new ObjectGuid(0x80003000u + (uint)i), item);
            }

            return vendor;
        }
    }
}
