using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Database.Models.Shard;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Network;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;
using ACE.Server.WorldObjects.Managers;

using Position = ACE.Entity.Position;

namespace ACE.Server.Tests.Network.Outbound
{
    [TestClass]
    public class GameEventPlayerDescriptionBytesTests
    {
        [TestMethod]
        [DataRow(false, false)]     // nothing that can be left out
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void TheSameBytesAsBefore(bool full, bool plussed)
        {
            var player = OutboundBytes.NewFullPlayer(0x50000ABC);

            if (full)
                Fill(player);

            player.Character.IsPlussed = plussed;

            var expected = OutboundBytes.Event(player.Session, GameEventType.PlayerDescription, writer => OldStatements(writer, player));

            player.Session.GameEventSequence--;

            OutboundBytes.Same(expected, new GameEventPlayerDescription(player.Session));
        }

        private static void Fill(Player player)
        {
            var character = player.Character;

            character.GameplayOptions = new byte[] { 1, 0, 0, 0, 0, 0, 0, 0 };

            for (var i = 0u; i < 12; i++)
            {
                player.SetProperty((PropertyInt)SendOnLoginProperties.PropertiesInt.ElementAt((int)i * 5), (int)i);
                player.SetProperty((PropertyDataId)SendOnLoginProperties.PropertiesDataId.ElementAt((int)i % SendOnLoginProperties.PropertiesDataId.Count), i);

                character.CharacterPropertiesShortcutBar.Add(new CharacterPropertiesShortcutBar { ShortcutBarIndex = i * 5 % 18 + 1, ShortcutObjectId = 0x80000100 + i });
                character.CharacterPropertiesSpellBar.Add(new CharacterPropertiesSpellBar { SpellBarNumber = i % 8 + 1, SpellBarIndex = i / 8 + 1, SpellId = 1 + i * 7 });
                character.CharacterPropertiesFillCompBook.Add(new CharacterPropertiesFillCompBook { SpellComponentId = (int)(i * 331), QuantityToRebuy = (int)i });

                var item = i % 4 == 0 ? OutboundBytes.NewObject<Container>(0x80000100 + i) : (WorldObject)OutboundBytes.NewObject<GenericObject>(0x80000100 + i);
                item.Biota.WeenieType = i % 4 == 0 ? WeenieType.Container : WeenieType.Generic;
                item.PlacementPosition = (int)(i * 7 % 12);

                if (i % 4 == 1)
                    item.RequiresPackSlot = true;

                if (i % 3 != 2)
                    player.Inventory[item.Guid] = item;
                else
                {
                    item.CurrentWieldedLocation = EquipMask.HeadWear;
                    player.EquippedObjects[item.Guid] = item;
                }
            }

            player.SetProperty(PropertyInt64.TotalExperience, 1234567890123);
            player.SetProperty(PropertyBool.IsPsr, false);
            player.SetProperty(PropertyString.DateOfBirth, "today");

            player.Biota.PropertiesSpellBook = new Dictionary<int, float> { [1] = 2f, [65] = 2f, [64] = 2f, [2054] = 2f, [6] = 2f };

            OutboundBytes.SetPosition(player, PositionType.LastOutsideDeath, new Position(0xA9B40021, 1, 2, 3, 0, 0, 0.6f, 0.8f));
        }

        // Two numbers differ, as the comments say.

        private static readonly PropertyIntComparer PropertyIntComparer = new PropertyIntComparer(64);
        private static readonly PropertyInt64Comparer PropertyInt64Comparer = new PropertyInt64Comparer(64);
        private static readonly PropertyBoolComparer PropertyBoolComparer = new PropertyBoolComparer(32);
        private static readonly PropertyFloatComparer PropertyDoubleComparer = new PropertyFloatComparer(32);
        private static readonly PropertyStringComparer PropertyStringComparer = new PropertyStringComparer(16);       // was 32
        private static readonly PropertyDataIdComparer PropertyDataIdComparer = new PropertyDataIdComparer(32);
        private static readonly PropertyInstanceIdComparer PropertyInstanceIdComparer = new PropertyInstanceIdComparer(32);
        private static readonly SkillComparer SkillComparer = new SkillComparer(32);
        private static readonly SpellComparer SpellComparer = new SpellComparer(64);

        [Flags]
        private enum DescriptionPropertyFlag
        {
            None            = 0x0000,
            PropertyInt32   = 0x0001,
            PropertyBool    = 0x0002,
            PropertyDouble  = 0x0004,
            PropertyDid     = 0x0008,
            PropertyString  = 0x0010,
            Position        = 0x0020,
            PropertyIid     = 0x0040,
            PropertyInt64   = 0x0080,
        }

        [Flags]
        private enum DescriptionVectorFlag
        {
            None        = 0x0000,
            Attribute   = 0x0001,
            Skill       = 0x0002,
            Spell       = 0x0100,
            Enchantment = 0x0200
        }

        private static void OldStatements(BinaryWriter writer, Player player)
        {

            var propertyFlags = DescriptionPropertyFlag.None;
            var propertyFlagsPos = writer.BaseStream.Position;

            writer.Write(0u);
            writer.Write((uint)player.WeenieType);

            var _propertiesInt = player.GetAllPropertyIntWhere(SendOnLoginProperties.PropertiesInt);

            if (_propertiesInt.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyInt32;

                PackableHashTable.WriteHeader(writer, _propertiesInt.Count, PropertyIntComparer.NumBuckets);

                var propertiesInt = new SortedDictionary<PropertyInt, int>(_propertiesInt, PropertyIntComparer);

                foreach (var property in propertiesInt)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(property.Value);
                }
            }

            var _propertiesInt64 = player.GetAllPropertyInt64Where(SendOnLoginProperties.PropertiesInt64);

            if (_propertiesInt64.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyInt64;

                PackableHashTable.WriteHeader(writer, _propertiesInt64.Count, PropertyInt64Comparer.NumBuckets);

                var propertiesInt64 = new SortedDictionary<PropertyInt64, long>(_propertiesInt64, PropertyInt64Comparer);

                foreach (var property in propertiesInt64)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(property.Value);
                }
            }

            var _propertiesBool = player.GetAllPropertyBoolsWhere(SendOnLoginProperties.PropertiesBool);

            if (_propertiesBool.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyBool;

                PackableHashTable.WriteHeader(writer, _propertiesBool.Count, PropertyBoolComparer.NumBuckets);

                var propertiesBool = new SortedDictionary<PropertyBool, bool>(_propertiesBool, PropertyBoolComparer);

                foreach (var property in propertiesBool)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(Convert.ToUInt32(property.Value));
                }
            }

            var _propertiesDouble = player.GetAllPropertyFloatWhere(SendOnLoginProperties.PropertiesDouble);

            if (_propertiesDouble.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyDouble;

                PackableHashTable.WriteHeader(writer, _propertiesDouble.Count, PropertyDoubleComparer.NumBuckets);

                var propertiesDouble = new SortedDictionary<PropertyFloat, double>(_propertiesDouble, PropertyDoubleComparer);

                foreach (var property in propertiesDouble)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(property.Value);
                }
            }

            var _propertiesString = player.GetAllPropertyStringWhere(SendOnLoginProperties.PropertiesString);

            if (_propertiesString.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyString;

                PackableHashTable.WriteHeader(writer, _propertiesString.Count, PropertyStringComparer.NumBuckets);

                var propertiesString = new SortedDictionary<PropertyString, string>(_propertiesString, PropertyStringComparer);

                foreach (var property in propertiesString)
                {
                    writer.Write((uint)property.Key);
                    if (property.Key == PropertyString.Name)
                    {
                        if (player.IsPlussed && player.CloakStatus < CloakStatus.Player)
                            writer.WriteString16L("+" + property.Value);
                        else
                            writer.WriteString16L(property.Value);
                    }
                    else
                        writer.WriteString16L(property.Value);
                }
            }

            var _propertiesDid = player.GetAllPropertyDataIdWhere(SendOnLoginProperties.PropertiesDataId);

            if (_propertiesDid.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyDid;

                PackableHashTable.WriteHeader(writer, _propertiesDid.Count, PropertyDataIdComparer.NumBuckets);

                var propertiesDid = new SortedDictionary<PropertyDataId, uint>(_propertiesDid, PropertyDataIdComparer);

                foreach (var property in propertiesDid)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(property.Value);
                }
            }

            var _propertiesIid = player.GetAllPropertyInstanceIdWhere(SendOnLoginProperties.PropertiesInstanceId);

            if (_propertiesIid.Count != 0)
            {
                propertyFlags |= DescriptionPropertyFlag.PropertyIid;

                PackableHashTable.WriteHeader(writer, _propertiesIid.Count, PropertyInstanceIdComparer.NumBuckets);

                var propertiesIid = new SortedDictionary<PropertyInstanceId, uint>(_propertiesIid, PropertyInstanceIdComparer);

                foreach (var property in propertiesIid)
                {
                    writer.Write((uint)property.Key);
                    writer.Write(property.Value);
                }
            }

            var lastOutsideDeath = player.GetPosition(PositionType.LastOutsideDeath);

            if (lastOutsideDeath != null)
            {
                propertyFlags |= DescriptionPropertyFlag.Position;

                PackableHashTable.WriteHeader(writer, 1, 16);

                writer.Write((uint)PositionType.LastOutsideDeath);
                lastOutsideDeath.Serialize(writer);
            }

            writer.WritePosition((uint)propertyFlags, propertyFlagsPos);

            DescriptionVectorFlag vectorFlags = DescriptionVectorFlag.Attribute | DescriptionVectorFlag.Skill;

            var knownSpells = player.Biota.CloneSpells(player.BiotaDatabaseLock);

            if (knownSpells.Count > 0)
                vectorFlags |= DescriptionVectorFlag.Spell;

            if (player.EnchantmentManager.HasEnchantments)
                vectorFlags |= DescriptionVectorFlag.Enchantment;

            writer.Write((uint)vectorFlags);

            writer.Write(player.WeenieClassId);        // was: whether the player has health, so always 1

            if ((vectorFlags & DescriptionVectorFlag.Attribute) != 0)
            {
                var attributeFlags = AttributeCache.Full;
                writer.Write((uint)attributeFlags);

                if ((attributeFlags & AttributeCache.Strength) != 0)
                {
                    writer.Write(player.Strength.Ranks);
                    writer.Write(player.Strength.StartingValue);
                    writer.Write(player.Strength.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Endurance) != 0)
                {
                    writer.Write(player.Endurance.Ranks);
                    writer.Write(player.Endurance.StartingValue);
                    writer.Write(player.Endurance.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Quickness) != 0)
                {
                    writer.Write(player.Quickness.Ranks);
                    writer.Write(player.Quickness.StartingValue);
                    writer.Write(player.Quickness.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Coordination) != 0)
                {
                    writer.Write(player.Coordination.Ranks);
                    writer.Write(player.Coordination.StartingValue);
                    writer.Write(player.Coordination.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Focus) != 0)
                {
                    writer.Write(player.Focus.Ranks);
                    writer.Write(player.Focus.StartingValue);
                    writer.Write(player.Focus.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Self) != 0)
                {
                    writer.Write(player.Self.Ranks);
                    writer.Write(player.Self.StartingValue);
                    writer.Write(player.Self.ExperienceSpent);
                }

                if ((attributeFlags & AttributeCache.Health) != 0)
                {
                    writer.Write(player.Health.Ranks);
                    writer.Write(player.Health.StartingValue);
                    writer.Write(player.Health.ExperienceSpent);
                    writer.Write(player.Health.Current);
                }

                if ((attributeFlags & AttributeCache.Stamina) != 0)
                {
                    writer.Write(player.Stamina.Ranks);
                    writer.Write(player.Stamina.StartingValue);
                    writer.Write(player.Stamina.ExperienceSpent);
                    writer.Write(player.Stamina.Current);
                }

                if ((attributeFlags & AttributeCache.Mana) != 0)
                {
                    writer.Write(player.Mana.Ranks);
                    writer.Write(player.Mana.StartingValue);
                    writer.Write(player.Mana.ExperienceSpent);
                    writer.Write(player.Mana.Current);
                }
            }

            if ((vectorFlags & DescriptionVectorFlag.Skill) != 0)
            {
                PackableHashTable.WriteHeader(writer, player.Skills.Count, SkillComparer.NumBuckets);

                var skills = new SortedDictionary<Skill, CreatureSkill>(player.Skills, SkillComparer);

                foreach (var kvp in skills)
                {

                    writer.Write((uint)kvp.Key);
                    writer.Write(kvp.Value.Ranks);
                    writer.Write((ushort)1u);
                    writer.Write((uint)kvp.Value.AdvancementClass);
                    writer.Write(kvp.Value.ExperienceSpent);
                    writer.Write(kvp.Value.InitLevel);
                    writer.Write(0u);
                    writer.Write(0d);
                }
            }

            if ((vectorFlags & DescriptionVectorFlag.Spell) != 0)
            {
                PackableHashTable.WriteHeader(writer, knownSpells.Count, SpellComparer.NumBuckets);

                var spells = new SortedDictionary<int, float>(knownSpells, SpellComparer);

                foreach (var spell in spells)
                {
                    writer.Write(spell.Key);

                    writer.Write(2f);
                }
            }

            if ((vectorFlags & DescriptionVectorFlag.Enchantment) != 0)
                player.EnchantmentManager.SendRegistry(writer);

            var optionFlags = CharacterOptionDataFlag.CharacterOptions2;

            optionFlags |= CharacterOptionDataFlag.SpellLists8;

            var shortcuts = player.GetShortcuts();
            if (shortcuts.Count > 0)
                optionFlags |= CharacterOptionDataFlag.Shortcut;

            if (player.Character.GameplayOptions != null && player.Character.GameplayOptions.Length > 0)
                optionFlags |= CharacterOptionDataFlag.GameplayOptions;

            var fillComps = player.Character.GetFillComponents(player.CharacterDatabaseLock);
            if (fillComps.Count > 0)
                optionFlags |= CharacterOptionDataFlag.DesiredComps;

            optionFlags |= CharacterOptionDataFlag.SpellbookFilters;

            writer.Write((uint)optionFlags);
            writer.Write(player.Character.CharacterOptions1);

            if (shortcuts.Count > 0)
                writer.Write(shortcuts);

            if ((optionFlags & CharacterOptionDataFlag.SpellLists8) != 0)
            {
                for (int i = 0; i <= 7; i++)
                {
                    var spells = player.GetSpellsInSpellBar(i);

                    writer.Write(spells.Count);
                    foreach (var spell in spells)
                        writer.Write(spell.SpellId);
                }
            }
            else
            {
                writer.Write(0u);
            }

            if ((optionFlags & CharacterOptionDataFlag.DesiredComps) != 0)
                writer.WriteOld(fillComps);

            writer.Write(player.Character.SpellbookFilters);

            if ((optionFlags & CharacterOptionDataFlag.CharacterOptions2) != 0)
                writer.Write(player.Character.CharacterOptions2);

            if ((optionFlags & CharacterOptionDataFlag.GameplayOptions) != 0)
                writer.Write(player.Character.GameplayOptions);

            writer.Write((uint)player.Inventory.Count);

            foreach (var item in player.Inventory.Values.Where(i => !i.UseBackpackSlot).OrderBy(i => i.PlacementPosition))
            {
                writer.Write(item.Guid.Full);
                writer.Write((uint)ContainerType.NonContainer);
            }

            foreach (var item in player.Inventory.Values.Where(i => i.UseBackpackSlot).OrderBy(i => i.PlacementPosition))
            {
                writer.Write(item.Guid.Full);
                if (item.WeenieType == WeenieType.Container)
                    writer.Write((uint)ContainerType.Container);
                else
                    writer.Write((uint)ContainerType.Foci);
            }

            writer.Write((uint)player.EquippedObjects.Values.Count);
            foreach (var item in player.EquippedObjects.Values)
            {
                writer.Write(item.Guid.Full);
                writer.Write((uint)(item.CurrentWieldedLocation ?? 0));
                writer.Write((uint)(item.ClothingPriority ?? 0));
            }

        }
    }
}
