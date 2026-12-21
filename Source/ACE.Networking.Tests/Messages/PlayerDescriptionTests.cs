using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameEvents;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class PlayerDescriptionTests
    {
        private static readonly IReadOnlyList<uint>[] OneTab = { Array.Empty<uint>() };

        [TestMethod]
        public void EachOptionalValue_OfPlayerOptions_HasItsOwnFlag_AndComesBackAlone()
        {
            var optional = typeof(PlayerOptions).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.CanWrite && property.Name != nameof(PlayerOptions.Options1) && property.Name != nameof(PlayerOptions.SpellBars))
                .ToArray();

            // The shortcuts, the components, the filters, the second options, the format, the settings by number and the gameplay options
            Assert.HasCount(7, optional);

            foreach (var property in optional)
            {
                object boxed = new PlayerOptions { Options1 = CharacterOptions1.AutoTarget };

                property.SetValue(boxed, MessageDefinitions.CreateSample(property.PropertyType));

                var written = Write((PlayerOptions)boxed);

                Assert.AreEqual(1, BitOperations.PopCount(BitConverter.ToUInt32(written, 0)), property.Name);
                Assert.AreEqual(0, written.Length % 4, property.Name);

                var back = Read<PlayerOptions>(written);

                Assert.AreEqual(CharacterOptions1.AutoTarget, back.Options1);
                Assert.HasCount(1, back.SpellBars);

                foreach (var other in optional)
                    Assert.AreEqual(other == property, IsSet(other.GetValue(back)), $"{other.Name}, when {property.Name} is set");

                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)), property.Name);
            }
        }

        [TestMethod]
        public void ASpellBar_HasOneFiveSevenOrEightTabs()
        {
            var cases = new (int Tabs, CharacterOptionDataFlag Flag)[]
            {
                (1, 0), (5, CharacterOptionDataFlag.MultiSpellList), (7, CharacterOptionDataFlag.ExtendedMultiSpellLists), (8, CharacterOptionDataFlag.SpellLists8),
            };

            foreach (var (tabs, flag) in cases)
            {
                var bars = Enumerable.Range(0, tabs).Select(tab => (IReadOnlyList<uint>)new[] { (uint)tab + 1, 0x00020000u + (uint)tab }).ToArray();
                var written = Write(new PlayerOptions { SpellBars = bars });

                // The flags and the first options, then each tab: its count and two spells
                Assert.HasCount(8 + (tabs * 12), written);
                Assert.AreEqual((uint)flag, BitConverter.ToUInt32(written, 0));

                var back = Read<PlayerOptions>(written);

                Assert.HasCount(tabs, back.SpellBars);

                for (var tab = 0; tab < tabs; tab++)
                    CollectionAssert.AreEqual(bars[tab].ToArray(), back.SpellBars[tab].ToArray());
            }

            // No tabs at all are sent as one without spells
            Assert.AreEqual("000000000000000000000000", Convert.ToHexString(Write(default(PlayerOptions))));

            foreach (var tabs in new[] { 2, 3, 4, 6, 9 })
                Assert.ThrowsExactly<ArgumentException>(() => Write(new PlayerOptions { SpellBars = new IReadOnlyList<uint>[tabs] }), tabs.ToString());

            // The client looks for five tabs first, then seven, then eight
            var both = Write(new PlayerOptions { SpellBars = new IReadOnlyList<uint>[5] });

            BitConverter.TryWriteBytes(both.AsSpan(0), (uint)(CharacterOptionDataFlag.MultiSpellList | CharacterOptionDataFlag.SpellLists8));

            Assert.HasCount(5, Read<PlayerOptions>(both).SpellBars);
        }

        [TestMethod]
        public void GameplayOptions_EndWhereTheirPropertiesEnd()
        {
            var options = new PlayerOptions { SpellBars = OneTab, GameplayOptions = MessageDefinitions.SampleGameplayOptions };
            var written = Write(options);

            // 18 bytes of options, and 2 to bring the next value to a multiple of 4
            Assert.HasCount(12 + 20, written);
            Assert.AreEqual((uint)CharacterOptionDataFlag.GameplayOptions, BitConverter.ToUInt32(written, 0));

            // Whatever follows is not theirs
            var followed = written.Concat(new byte[] { 0xAA, 0xBB, 0xCC, 0xDD }).ToArray();
            var reader = new MessageReader(followed);
            var back = PlayerOptions.Read(ref reader);

            Assert.IsFalse(reader.Failed);
            Assert.AreEqual(written.Length, reader.Position);
            Assert.AreEqual(Convert.ToHexString(MessageDefinitions.SampleGameplayOptions), Convert.ToHexString(back.GameplayOptions.Span));

            // A server that kept the client's padding with them sends the same bytes
            var padded = MessageDefinitions.SampleGameplayOptions.Concat(new byte[2]).ToArray();

            Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(options with { GameplayOptions = padded })));

            // A property that the retail client doesn't keep there
            var unknown = (byte[])written.Clone();

            unknown[12 + 10] = 0x99;

            reader = new MessageReader(unknown);
            PlayerOptions.Read(ref reader);

            Assert.IsTrue(reader.Failed);

            // Options that stop in the middle of a property
            for (var length = 13; length < 12 + 18; length++)
            {
                reader = new MessageReader(written.AsSpan(0, length));
                PlayerOptions.Read(ref reader);

                Assert.IsTrue(reader.Failed, length.ToString());
            }
        }

        [TestMethod]
        public void GameplayOptions_CanHoldWindows_WithTitlesAndPlacements()
        {
            var blob = new List<byte>();

            void Number(uint value) => blob.AddRange(BitConverter.GetBytes(value));

            void Property(uint name, params byte[] value)
            {
                Number(name);
                Number(name);
                blob.AddRange(value);
            }

            // The version, then a table of one entry: the array of windows
            Number(1);
            blob.AddRange(new byte[] { 0x10, 0x01 });
            Number(0x1000008C);
            Number(0x1000008C);

            // Two windows, each a table
            Number(2);

            for (var window = 0; window < 2; window++)
            {
                Number(0x1000008B);
                blob.AddRange(new byte[] { 0x10, 0x03 });
                Property(0x10000086, 0x10, 0x00, 0x00, 0x00);
                Property(0x1000008A, 0x01);

                // A title: its text in 16-bit characters, no other texts, and no values to put into it
                Property(0x1000008D, 0x01, 0x02, (byte)'O', 0x00, (byte)'k', 0x00, 0x00, 0x00, 0x00);
            }

            var options = new PlayerOptions { SpellBars = OneTab, GameplayOptions = blob.ToArray() };
            var written = Write(options);
            var reader = new MessageReader(written);
            var back = PlayerOptions.Read(ref reader);

            Assert.IsFalse(reader.Failed);
            Assert.AreEqual(0, reader.Remaining);
            Assert.AreEqual(Convert.ToHexString(blob.ToArray()), Convert.ToHexString(back.GameplayOptions.Span));

            // Tables that hold tables without end
            var nested = new List<byte>(BitConverter.GetBytes(1u));

            for (var depth = 0; depth < 40; depth++)
            {
                nested.AddRange(new byte[] { 0x10, 0x01 });
                nested.AddRange(BitConverter.GetBytes(0x1000008Bu));
                nested.AddRange(BitConverter.GetBytes(0x1000008Bu));
            }

            nested.AddRange(new byte[] { 0x10, 0x00 });

            reader = new MessageReader(Write(options with { GameplayOptions = nested.ToArray() }));
            PlayerOptions.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void EachPart_OfAPlayerDescription_HasItsOwnFlag_AndComesBackAlone()
        {
            var optional = typeof(GameEventPlayerDescription).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.CanWrite && (!property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) != null))
                .Where(property => property.Name != nameof(GameEventPlayerDescription.Inventory) && property.Name != nameof(GameEventPlayerDescription.Equipped))
                .ToArray();

            // Eight tables of properties, and the attributes, the skills, the spells and the enchantments
            Assert.HasCount(12, optional);

            foreach (var property in optional)
            {
                object boxed = new GameEventPlayerDescription { WeenieType = WeenieType.Creature, ClassId = 43480 };

                property.SetValue(boxed, MessageDefinitions.CreateSample(property.PropertyType));

                var written = Write((GameEventPlayerDescription)boxed);
                var reader = new MessageReader(written);

                Assert.IsTrue(GameEventPlayerDescription.TryRead(ref reader, out var back), property.Name);
                Assert.AreEqual(0, reader.Remaining, property.Name);

                // One flag in all: among the properties, or among the parts of a character, whose flags follow the tables
                var tables = BitConverter.ToUInt32(written, 0);
                var parts = BitConverter.ToUInt32(written, written.Length - 12 - 8 - 8 - PartSize(back));

                Assert.AreEqual(1, BitOperations.PopCount(tables) + BitOperations.PopCount(parts), property.Name);

                foreach (var other in optional)
                    Assert.AreEqual(other == property, other.GetValue(back) != null, $"{other.Name}, when {property.Name} is set");

                Assert.AreEqual(WeenieType.Creature, back.WeenieType);
                Assert.AreEqual(43480u, back.ClassId);
                Assert.IsEmpty(back.Inventory);
                Assert.IsEmpty(back.Equipped);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)), property.Name);
            }
        }

        [TestMethod]
        public void APlayerDescription_WithAPartThatOnlyACreatureHas_IsRefused()
        {
            var written = Write(new GameEventPlayerDescription { WeenieType = WeenieType.Creature });

            // No properties: the two flag words of the properties, then the parts of a character
            Assert.HasCount(8 + 8 + 12 + 8, written);
            Assert.AreEqual(0u, BitConverter.ToUInt32(written, 8));

            // 0x4 is the body, 0x8 to 0x80 and 0x400 and 0x800 are what a creature says, drops and spawns
            foreach (var part in new uint[] { 0x004, 0x008, 0x010, 0x020, 0x040, 0x080, 0x400, 0x800 })
            {
                var changed = (byte[])written.Clone();

                BitConverter.TryWriteBytes(changed.AsSpan(8), part);

                var reader = new MessageReader(changed);

                Assert.IsFalse(GameEventPlayerDescription.TryRead(ref reader, out _), part.ToString("X"));
            }
        }

        [TestMethod]
        public void ASkill_IsSentInTheLayoutOfTheEnd_AndNoOther()
        {
            var skill = new SkillState(Skill.MeleeDefense, 208, SkillAdvancementClass.Specialized, 4_000_000_000, 10, 250, 12.5);
            var written = Write(skill);

            Assert.HasCount(32, written);
            Assert.AreEqual((uint)Skill.MeleeDefense, BitConverter.ToUInt32(written, 0));
            Assert.AreEqual(208, BitConverter.ToUInt16(written, 4));
            Assert.AreEqual(1, BitConverter.ToUInt16(written, 6));
            Assert.AreEqual(skill, Read<SkillState>(written));
            Assert.AreEqual((uint)Skill.MeleeDefense, skill.Key);

            // The layout before it, in which the free levels were part of the experience
            written[6] = 0;

            var reader = new MessageReader(written);

            SkillState.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void ASpell_IsSentWithTwoAddedToItsLikelihood()
        {
            foreach (var likelihood in new[] { 0f, 0.05f, 0.25f, 1f })
            {
                var written = Write(new SpellBookPage(2053, likelihood));

                Assert.HasCount(8, written);
                Assert.AreEqual(likelihood + 2f, BitConverter.ToSingle(written, 4));

                // The sum has fewer digits for the likelihood than the likelihood had, and what was sent comes back as it was sent
                var back = Read<SpellBookPage>(written);

                Assert.AreEqual(likelihood, back.CastingLikelihood, 0.000001f);
                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)));
            }

            Assert.AreEqual(new SpellBookPage(2053, 0.25f), Read<SpellBookPage>(Write(new SpellBookPage(2053, 0.25f))));

            // The layout before it, and a value that is not a number
            foreach (var sent in new[] { 0f, 1.99f, float.NaN })
            {
                var written = Write(new SpellBookPage(2053, 0f));

                BitConverter.TryWriteBytes(written.AsSpan(4), sent);

                var reader = new MessageReader(written);

                SpellBookPage.Read(ref reader);

                Assert.IsTrue(reader.Failed, sent.ToString());
            }
        }

        [TestMethod]
        public void Attributes_AreSentByTheirFlags()
        {
            var strength = new AttributeState(10, 100, 5000);
            var mana = new VitalState(20, 0, 9000, 150);

            var written = Write(new AttributeSet(strength, null, null, null, null, null, null, null, mana));

            Assert.HasCount(4 + 12 + 16, written);
            Assert.AreEqual((uint)(AttributeCache.Strength | AttributeCache.Mana), BitConverter.ToUInt32(written, 0));

            var back = Read<AttributeSet>(written);

            Assert.AreEqual(strength, back.Strength);
            Assert.AreEqual(mana, back.Mana);
            Assert.IsNull(back.Endurance);
            Assert.IsNull(back.Health);

            Assert.HasCount(4 + (6 * 12) + (3 * 16), Write((AttributeSet)MessageDefinitions.CreateSample(typeof(AttributeSet))));

            // A flag that no attribute has
            BitConverter.TryWriteBytes(written.AsSpan(0), 0x200u);

            var reader = new MessageReader(written);

            AttributeSet.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void Enchantments_AreSentInTheClientsOrder_WithTheCooldownsBeforeTheVitae()
        {
            var enchantment = (Enchantment)MessageDefinitions.CreateSample(typeof(Enchantment));
            var one = Write(enchantment);

            var registry = new EnchantmentRegistry { Cooldowns = new[] { enchantment with { SpellId = 0x8001 } }, Vitae = enchantment with { SpellId = 666 } };
            var written = Write(registry);

            Assert.HasCount(4 + 4 + one.Length + one.Length, written);
            Assert.AreEqual((uint)(EnchantmentMask.Cooldown | EnchantmentMask.Vitae), BitConverter.ToUInt32(written, 0));

            // The list of cooldowns with its count, then the vitae without one
            Assert.AreEqual(1u, BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(0x8001, BitConverter.ToUInt16(written, 8));
            Assert.AreEqual(666, BitConverter.ToUInt16(written, 8 + one.Length));

            var back = Read<EnchantmentRegistry>(written);

            Assert.IsNull(back.Multiplicative);
            Assert.IsNull(back.Additive);
            Assert.HasCount(1, back.Cooldowns);
            Assert.AreEqual((ushort)666, back.Vitae.Value.SpellId);

            Assert.AreEqual("00000000", Convert.ToHexString(Write(default(EnchantmentRegistry))));
        }

        [TestMethod]
        public void SettingsByNumber_AreFourTables()
        {
            var generic = new GenericQualities { Strings = new[] { new GenericStringValue(GenericQualities.TimestampFormat, "%H:%M") } };
            var written = Write(generic);

            // The flags, the header of the table, the number and the text with its length and its padding
            Assert.HasCount(4 + 4 + 4 + 8, written);
            Assert.AreEqual(0x8u, BitConverter.ToUInt32(written, 0));

            // One entry, and the 8 buckets of the retail client's table
            Assert.AreEqual((ushort)1, BitConverter.ToUInt16(written, 4));
            Assert.AreEqual((ushort)8, BitConverter.ToUInt16(written, 6));

            var back = Read<GenericQualities>(written);

            Assert.IsNull(back.Ints);
            Assert.IsNull(back.Bools);
            Assert.IsNull(back.Floats);
            Assert.AreEqual("%H:%M", back.Strings.Single().Value);

            var all = (GenericQualities)MessageDefinitions.CreateSample(typeof(GenericQualities));

            Assert.AreEqual(0xFu, BitConverter.ToUInt32(Write(all), 0));

            // The table of whole numbers comes first, and has 16
            Assert.AreEqual((ushort)16, BitConverter.ToUInt16(Write(all), 6));

            BitConverter.TryWriteBytes(written.AsSpan(0), 0x18u);

            var reader = new MessageReader(written);

            GenericQualities.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        /// <summary>
        /// The size of the parts of a character that a description has.
        /// </summary>
        private static int PartSize(GameEventPlayerDescription description)
        {
            var size = 0;

            if (description.Attributes != null)
                size += Write(description.Attributes.Value).Length;

            if (description.Skills != null)
                size += 4 + (description.Skills.Count * 32);

            if (description.Spells != null)
                size += 4 + (description.Spells.Count * 8);

            if (description.Enchantments != null)
                size += Write(description.Enchantments.Value).Length;

            return size;
        }

        private static bool IsSet(object value)
        {
            return value != null && !(value is ReadOnlyMemory<byte> bytes && bytes.IsEmpty);
        }

        private static byte[] Write(GameEventPlayerDescription message)
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                message.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        private static byte[] Write<T>(T structure) where T : IMessageStructure<T>
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                structure.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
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
