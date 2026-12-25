using System.Collections.Generic;
using System.Linq;

using ACE.Database.Models.Shard;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventPlayerDescription;
using EnchantmentRegistry = ACE.Server.Network.Structure.EnchantmentRegistry;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// All of the player's own data, sent when the character enters the world: CACQualities, BaseQualities, PlayerModule, and other structures
    /// </summary>
    public class GameEventPlayerDescription : GameEventMessage
    {
        private const int SpellBars = 8;

        public GameEventPlayerDescription(Session session)
            : base(GameEventType.PlayerDescription, GameMessageGroup.UIQueue, session, Build(session.Player))
        {
        }

        private static byte[] Build(Player player)
        {
            var ints = player.GetAllPropertyIntWhere(SendOnLoginProperties.PropertiesInt);
            var int64s = player.GetAllPropertyInt64Where(SendOnLoginProperties.PropertiesInt64);
            var bools = player.GetAllPropertyBoolsWhere(SendOnLoginProperties.PropertiesBool);
            var floats = player.GetAllPropertyFloatWhere(SendOnLoginProperties.PropertiesDouble);
            var strings = player.GetAllPropertyStringWhere(SendOnLoginProperties.PropertiesString);
            var dataIds = player.GetAllPropertyDataIdWhere(SendOnLoginProperties.PropertiesDataId);
            var instanceIds = player.GetAllPropertyInstanceIdWhere(SendOnLoginProperties.PropertiesInstanceId);

            if (player.IsPlussed && player.CloakStatus < CloakStatus.Player && strings.TryGetValue(PropertyString.Name, out var name))
                strings[PropertyString.Name] = "+" + name;

            var lastOutsideDeath = player.GetPosition(PositionType.LastOutsideDeath);

            var knownSpells = player.Biota.CloneSpells(player.BiotaDatabaseLock);

            return BuildEvent(player.Session, new Definition
            {
                WeenieType = player.WeenieType,

                Ints = ints.Count != 0 ? ints.ToTable(64, (property, value) => new IntPropertyValue(property, value)) : null,
                Int64s = int64s.Count != 0 ? int64s.ToTable(64, (property, value) => new Int64PropertyValue(property, value)) : null,
                Bools = bools.Count != 0 ? bools.ToTable(32, (property, value) => new BoolPropertyValue(property, value)) : null,
                Floats = floats.Count != 0 ? floats.ToTable(32, (property, value) => new FloatPropertyValue(property, value)) : null,
                Strings = strings.Count != 0 ? strings.ToTable(16, (property, value) => new StringPropertyValue(property, value)) : null,
                DataIds = dataIds.Count != 0 ? dataIds.ToTable(32, (property, value) => new DataIdPropertyValue(property, value)) : null,
                InstanceIds = instanceIds.Count != 0 ? instanceIds.ToTable(32, (property, value) => new InstanceIdPropertyValue(property, value)) : null,
                Positions = lastOutsideDeath != null ? new[] { new PositionPropertyValue(PositionType.LastOutsideDeath, lastOutsideDeath.ToDefinition()) } : null,

                ClassId = player.WeenieClassId,
                Attributes = new AttributeSet(
                    ToState(player.Strength),
                    ToState(player.Endurance),
                    ToState(player.Quickness),
                    ToState(player.Coordination),
                    ToState(player.Focus),
                    ToState(player.Self),
                    ToState(player.Health),
                    ToState(player.Stamina),
                    ToState(player.Mana)),
                Skills = player.Skills.ToTable(32, (skill, s) => new SkillState(skill, s.Ranks, s.AdvancementClass, s.ExperienceSpent, s.InitLevel, 0, 0)),
                Spells = knownSpells.Count > 0 ? knownSpells.ToTable(64, (spellId, _) => new SpellBookPage((uint)spellId, 0)) : null,
                Enchantments = player.EnchantmentManager.HasEnchantments ? new EnchantmentRegistry(player).ToDefinition() : null,

                Options = GetOptions(player),
                Inventory = GetInventory(player),
                Equipped = player.EquippedObjects.Values.Select(i => new InventoryPlacement(i.Guid.Full, i.CurrentWieldedLocation ?? 0, i.ClothingPriority ?? 0)).ToList(),
            });
        }

        private static AttributeState ToState(CreatureAttribute attribute)
        {
            return new AttributeState(attribute.Ranks, attribute.StartingValue, attribute.ExperienceSpent);
        }

        private static VitalState ToState(CreatureVital vital)
        {
            return new VitalState(vital.Ranks, vital.StartingValue /* always appears to be 0 */, vital.ExperienceSpent, vital.Current);
        }

        private static PlayerOptions GetOptions(Player player)
        {
            var shortcuts = player.GetShortcuts();

            var fillComps = player.Character.GetFillComponents(player.CharacterDatabaseLock);

            var spellBars = new List<uint>[SpellBars];

            for (var i = 0; i < SpellBars; i++)
                spellBars[i] = player.GetSpellsInSpellBar(i).ConvertAll(s => s.SpellId);

            return new PlayerOptions
            {
                Options1 = (CharacterOptions1)player.Character.CharacterOptions1,
                Shortcuts = shortcuts.Count > 0 ? shortcuts.ConvertAll(s => s.ToDefinition()) : null,
                SpellBars = spellBars,
                DesiredComponents = fillComps.Count > 0 ? fillComps.OrderBy(c => c.SpellComponentId % 256).Select(c => new DesiredComponent((uint)c.SpellComponentId, c.QuantityToRebuy)).ToList() : null,
                SpellbookFilters = player.Character.SpellbookFilters,
                Options2 = (CharacterOptions2)player.Character.CharacterOptions2,
                GameplayOptions = player.Character.GameplayOptions,
            };
        }

        private static List<ContentProfile> GetInventory(Player player)
        {
            var contents = new List<ContentProfile>();

            // all of the non-containers and foci
            foreach (var item in player.Inventory.Values.Where(i => !i.UseBackpackSlot).OrderBy(i => i.PlacementPosition))
                contents.Add(new ContentProfile(item.Guid.Full, ContainerType.NonContainer));

            // Containers and foci go in side slots, they come last with their own placement order.
            foreach (var item in player.Inventory.Values.Where(i => i.UseBackpackSlot).OrderBy(i => i.PlacementPosition))
                contents.Add(new ContentProfile(item.Guid.Full, item.WeenieType == WeenieType.Container ? ContainerType.Container : ContainerType.Foci));

            return contents;
        }
    }
}
