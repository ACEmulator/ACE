using System;
using System.Linq;
using System.Numerics;
using System.Reflection;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class ObjectDescriptionTests
    {
        [TestMethod]
        public void EachOptionalValue_OfAPhysicsDescription_HasItsOwnFlag_AndComesBackAlone()
        {
            var optional = OptionalProperties(typeof(PhysicsDescription));

            // The movement, the placement and sixteen more
            Assert.HasCount(18, optional);

            foreach (var property in optional)
            {
                object boxed = new PhysicsDescription { State = PhysicsState.Gravity, Sequences = new ObjectSequences(1, 2, 3, 4, 5, 6, 7, 8, 9) };

                property.SetValue(boxed, MessageDefinitions.CreateSample(property.PropertyType));

                var written = Write((PhysicsDescription)boxed);

                Assert.AreEqual(1, BitOperations.PopCount(BitConverter.ToUInt32(written, 0)), property.Name);
                Assert.AreEqual(0, written.Length % 4, property.Name);

                var back = Read<PhysicsDescription>(written);

                foreach (var other in optional)
                    Assert.AreEqual(other == property, other.GetValue(back) != null, $"{other.Name}, when {property.Name} is set");

                Assert.AreEqual(new ObjectSequences(1, 2, 3, 4, 5, 6, 7, 8, 9), back.Sequences);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)), property.Name);
            }

            // With none of them: the flags, the state, nine sequences and the padding
            var bare = Write(new PhysicsDescription { State = PhysicsState.Gravity });

            Assert.HasCount(4 + 4 + 18 + 2, bare);
            Assert.AreEqual(0u, BitConverter.ToUInt32(bare, 0));
        }

        [TestMethod]
        public void EachOptionalValue_OfAWeenieDescription_HasItsOwnFlag_AndComesBackAlone()
        {
            var optional = OptionalProperties(typeof(WeenieDescription)).Where(property => property.Name != nameof(WeenieDescription.Name)).ToArray();

            // The 32 bits of the first flags and the four of the second
            Assert.HasCount(36, optional);

            foreach (var property in optional)
            {
                object boxed = new WeenieDescription { Name = "x", ClassId = 1, IconId = 0x06001234, Type = ItemType.Misc, ObjectFlags = ObjectDescriptionFlag.Attackable };

                property.SetValue(boxed, MessageDefinitions.CreateSample(property.PropertyType));

                var written = Write((WeenieDescription)boxed);

                // The flags, the name in 4 bytes, the class and the icon in 2 each, the type, the object's flags, and then the second flags when there are any
                var flags = BitConverter.ToUInt32(written, 0);
                var objectFlags = (ObjectDescriptionFlag)BitConverter.ToUInt32(written, 16);
                var flags2 = (objectFlags & ObjectDescriptionFlag.IncludesSecondHeader) != 0 ? BitConverter.ToUInt32(written, 20) : 0;

                Assert.AreEqual(1, BitOperations.PopCount(flags) + BitOperations.PopCount(flags2), property.Name);
                Assert.AreEqual(0, written.Length % 4, property.Name);

                var back = Read<WeenieDescription>(written);

                foreach (var other in optional)
                    Assert.AreEqual(other == property, other.GetValue(back) != null, $"{other.Name}, when {property.Name} is set");

                Assert.AreEqual("x", back.Name);
                Assert.AreEqual(0x06001234u, back.IconId);
                Assert.AreEqual(ObjectDescriptionFlag.Attackable, back.ObjectFlags & ~ObjectDescriptionFlag.IncludesSecondHeader);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)), property.Name);
            }
        }

        [TestMethod]
        public void AWeenieDescription_KeepsASecondHeaderThatSaysNothing()
        {
            var weenie = new WeenieDescription { Name = "x", ObjectFlags = ObjectDescriptionFlag.IncludesSecondHeader };
            var written = Write(weenie);

            Assert.HasCount(24, written);
            Assert.AreEqual(0u, BitConverter.ToUInt32(written, 20));
            Assert.AreEqual(weenie, Read<WeenieDescription>(written));

            // A name that is null is sent as an empty one
            Assert.AreEqual(string.Empty, Read<WeenieDescription>(Write(new WeenieDescription())).Name);
        }

        [TestMethod]
        public void APhysicsDescription_SendsItsMovementWithItsLength_AndThenNoPlacement()
        {
            var movement = new MovementData { Type = MovementType.Invalid, CurrentStyle = MotionStance.NonCombat, State = new InterpretedMotionState { ForwardCommand = MotionCommand.RunForward } };
            var written = Write(new PhysicsDescription { Movement = movement, IsMovementAutonomous = true, Placement = Placement.Resting });

            Assert.AreEqual((uint)PhysicsDescriptionFlag.Movement, BitConverter.ToUInt32(written, 0));

            // The kind, the flags and the stance, the state's flags, and one command with its padding
            Assert.AreEqual(12u, BitConverter.ToUInt32(written, 8));
            Assert.AreEqual(1u, BitConverter.ToUInt32(written, 24));

            var back = Read<PhysicsDescription>(written);

            Assert.IsTrue(back.IsMovementAutonomous);
            Assert.IsNull(back.Placement);
            Assert.AreEqual(MotionCommand.RunForward, back.Movement.Value.State.ForwardCommand);

            // A length that is not the movement's
            foreach (var length in new[] { 8u, 16u })
            {
                BitConverter.TryWriteBytes(written.AsSpan(8), length);

                var reader = new MessageReader(written);

                PhysicsDescription.Read(ref reader);

                Assert.IsTrue(reader.Failed, length.ToString());
            }

            // retail: a movement of no length has nothing after it
            var empty = new byte[4 + 4 + 4 + 18 + 2];

            BitConverter.TryWriteBytes(empty, (uint)PhysicsDescriptionFlag.Movement);

            Assert.IsNull(Read<PhysicsDescription>(empty).Movement);
        }

        [TestMethod]
        public void AnAppearance_SendsItsPaletteOnlyWithSubPalettes()
        {
            var plain = Write(new ObjectAppearance(0x04001234, null, null, null));

            CollectionAssert.AreEqual(new byte[] { 0x11, 0, 0, 0 }, plain);
            Assert.AreEqual(0u, Read<ObjectAppearance>(plain).PaletteId);
            Assert.IsEmpty(Read<ObjectAppearance>(plain).SubPalettes);

            var dressed = new ObjectAppearance(
                0x0400007E,
                new[] { new SubPaletteChange(0x04001F8B, 0, 24), new SubPaletteChange(0x04001FDB, 24, 8) },
                new[] { new TextureChange(5, 0x050003D8, 0x050000A1) },
                new[] { new AnimPartChange(0, 0x01000BB0), new AnimPartChange(9, 0x010047C1) });

            var written = Write(dressed);

            // The header, the palette, two sub-palettes of 4 bytes, a texture of 5, a part of 3 and one of 5 with its far id, and the padding
            Assert.HasCount(4 + 2 + 8 + 5 + 3 + 5 + 1, written);
            CollectionAssert.AreEqual(new byte[] { 0x11, 2, 1, 2, 0x7E, 0x00 }, written.Take(6).ToArray());

            var back = Read<ObjectAppearance>(written);

            Assert.AreEqual(0x0400007Eu, back.PaletteId);
            CollectionAssert.AreEqual(dressed.SubPalettes.ToArray(), back.SubPalettes.ToArray());
            CollectionAssert.AreEqual(dressed.TextureChanges.ToArray(), back.TextureChanges.ToArray());
            CollectionAssert.AreEqual(dressed.AnimPartChanges.ToArray(), back.AnimPartChanges.ToArray());

            // Colors are counted in eights, and a length of zero is the whole palette
            Assert.AreEqual(192, back.SubPalettes[1].FirstColor);
            Assert.AreEqual(64, back.SubPalettes[1].ColorCount);
            Assert.AreEqual(2048, new SubPaletteChange(0x04001F8B, 0, 0).ColorCount);

            // Another version of the layout
            written[0] = 0x10;

            var reader = new MessageReader(written);

            ObjectAppearance.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void AnAppearance_TakesAtMost255ChangesOfAKind()
        {
            var appearance = new ObjectAppearance(0, null, new TextureChange[256], null);

            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                var writer = new MessageWriter(new byte[4096]);

                appearance.Write(ref writer);
            });
        }

        [TestMethod]
        public void HouseRestrictions_AreReadInTheOneLayoutThatWasSent()
        {
            var restrictions = new HouseRestrictions(1, 0x50000001, new[] { new HouseGuest(0x50000002, true), new HouseGuest(0x50000003, false) });
            var written = Write(restrictions);

            Assert.HasCount(16 + 16, written);
            Assert.AreEqual(HouseRestrictions.Version, BitConverter.ToUInt32(written, 0));
            Assert.AreEqual(2, BitConverter.ToUInt16(written, 12));

            var back = Read<HouseRestrictions>(written);

            Assert.IsTrue(back.IsOpen);
            Assert.AreEqual(0x50000001u, back.MonarchId);
            CollectionAssert.AreEqual(restrictions.Guests.ToArray(), back.Guests.ToArray());

            // The older layout, which the client reads and this doesn't
            BitConverter.TryWriteBytes(written, 0x10000001u);

            var reader = new MessageReader(written);

            HouseRestrictions.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void Sequences_AreNewerUpToHalfTheirRangeAhead()
        {
            Assert.IsTrue(ObjectSequences.IsNewer(5, 6));
            Assert.IsFalse(ObjectSequences.IsNewer(6, 5));
            Assert.IsFalse(ObjectSequences.IsNewer(5, 5));

            // Around the wrap
            Assert.IsTrue(ObjectSequences.IsNewer(0xFFFF, 0));
            Assert.IsTrue(ObjectSequences.IsNewer(0xFFF0, 0x0010));
            Assert.IsFalse(ObjectSequences.IsNewer(0, 0xFFFF));

            // Half the range
            Assert.IsTrue(ObjectSequences.IsNewer(0, 0x7FFF));
            Assert.IsFalse(ObjectSequences.IsNewer(0, 0x8000));
        }

        /// <summary>
        /// The values that are sent only when they are set: the ones that can be null.
        /// </summary>
        private static PropertyInfo[] OptionalProperties(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.CanWrite && (!property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) != null))
                .ToArray();
        }

        private static byte[] Write<T>(T structure) where T : IMessageStructure<T>
        {
            var writer = new MessageWriter(new byte[1024]);

            structure.Write(ref writer);

            return writer.WrittenSpan.ToArray();
        }

        private static T Read<T>(byte[] written) where T : IMessageStructure<T>
        {
            var reader = new MessageReader(written);
            var structure = T.Read(ref reader);

            Assert.IsFalse(reader.Failed);
            Assert.AreEqual(0, reader.Remaining);

            return structure;
        }
    }
}
