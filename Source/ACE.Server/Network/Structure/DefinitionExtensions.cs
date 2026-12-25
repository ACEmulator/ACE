using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;

using Library = ACE.Networking.Common.Messages.Structures;
using Messages = ACE.Networking.Common.Messages;

namespace ACE.Server.Network.Structure
{
    /// <summary>
    /// The server's structures as their definitions in ACE.Networking, which write them.
    /// </summary>
    public static class DefinitionExtensions
    {
        // The table's header has 768 buckets, and retail's servers sent the guests in the order of a table of 89
        private static readonly GuidComparer restrictionComparer = new GuidComparer(89);

        /// <summary>
        /// Writes a definition to a stream.
        /// </summary>
        public static void WriteDefinition<T>(this BinaryWriter writer, in T definition) where T : Messages.IMessageStructure<T>
        {
            var messageWriter = new Messages.MessageWriter(stackalloc byte[512], growable: true);

            try
            {
                definition.Write(ref messageWriter);

                writer.Write(messageWriter.WrittenSpan);
            }
            finally
            {
                messageWriter.Dispose();
            }
        }

        public static WorldPosition ToDefinition(this Position position)
        {
            return new WorldPosition(position.Cell, position.Pos, position.Rotation);
        }

        public static Library.AllegianceProfile ToDefinition(this AllegianceProfile profile)
        {
            uint totalMembers = 0;
            uint totalVassals = 0;

            if (profile.Allegiance != null && profile.Node != null)
            {
                totalMembers = (uint)profile.Node.Monarch.TotalFollowers + 1;       // includes monarch
                totalVassals = (uint)profile.Node.TotalFollowers;
            }

            return new Library.AllegianceProfile(totalMembers, totalVassals, new AllegianceHierarchy(profile).ToDefinition());
        }

        public static Library.AllegianceHierarchy ToDefinition(this AllegianceHierarchy hierarchy)
        {
            var allegiance = hierarchy.Profile.Allegiance;
            var node = hierarchy.Profile.Node;

            if (allegiance == null || node == null)
                return new Library.AllegianceHierarchy { BindPoint = new Position().ToDefinition() };

            // the monarch is sent apart from the others: the patron, the player and the player's vassals
            var records = new List<Library.AllegianceRecord>();

            if (node.Patron != null && !node.Patron.IsMonarch)
                records.Add(new Library.AllegianceRecord(node.Monarch.PlayerGuid.Full, node.Patron.ToDefinition()));

            if (!node.IsMonarch)
                records.Add(new Library.AllegianceRecord(node.Patron.PlayerGuid.Full, node.ToDefinition()));

            if (node.TotalVassals > 0)
            {
                foreach (var vassal in node.Vassals.Values)
                    records.Add(new Library.AllegianceRecord(node.PlayerGuid.Full, vassal.ToDefinition()));
            }

            return new Library.AllegianceHierarchy
            {
                // Left out: the officers, their titles and the message of the day. The titles are not in retail's packets,
                // and with them or the message decal fails to parse AllegianceUpdate.
                ChatRoomId = allegiance.Biota.Id,
                BindPoint = (allegiance.Sanctuary ?? new Position()).ToDefinition(),
                AllegianceName = allegiance.AllegianceName ?? allegiance.Monarch.Player.Name,
                Monarch = allegiance.Monarch.ToDefinition(),
                Records = records,
            };
        }

        public static Library.AllegianceData ToDefinition(this AllegianceNode node)
        {
            var player = PlayerManager.FindByGuid(node.PlayerGuid, out var playerIsOnline);

            var flags = Messages.AllegianceIndex.Undefined;

            if (playerIsOnline)
                flags |= Messages.AllegianceIndex.LoggedIn;

            if (!node.IsMonarch && node.Player.ExistedBeforeAllegianceXpChanges)
                flags |= Messages.AllegianceIndex.MayPassupExperience;

            return new Library.AllegianceData(
                player.Guid.Full,
                (uint)Math.Min(player.AllegianceXPCached, uint.MaxValue),
                (uint)Math.Min(player.AllegianceXPGenerated, uint.MaxValue),
                flags,
                (Gender)player.Gender,
                (HeritageGroup)player.Heritage,
                (ushort)node.Rank,
                (uint)player.Level,
                (ushort)player.GetCurrentLoyalty(),
                (ushort)player.GetCurrentLeadership(),
                0,
                0,
                player.Name);
        }

        public static Library.GameMoveData ToDefinition(this ChessMoveData move)
        {
            // which of these are sent goes by the type of the move, and the others can be null
            return new Library.GameMoveData(move.Type, move.PlayerGuid.Full, move.From?.X ?? 0, move.From?.Y ?? 0, move.To?.X ?? 0, move.To?.Y ?? 0, move.PieceGuid.Full);
        }

        public static Library.ContractTracker ToDefinition(this ContractTracker tracker)
        {
            return new Library.ContractTracker(tracker.Version, tracker.ContractId, (Messages.ContractStage)tracker.Stage, tracker.TimeWhenDone, tracker.TimeWhenRepeats);
        }

        public static Library.Fellow ToFellow(this Player player, uint shareLoot)
        {
            return new Library.Fellow(
                player.Guid.Full,
                0,      // TODO: cpCached - Perhaps cp stored up before distribution?
                0,      // TODO: lumCached - Perhaps lum stored up before distribution?
                (uint)(player.Level ?? 1),
                player.Health.MaxValue,
                player.Stamina.MaxValue,
                player.Mana.MaxValue,
                player.Health.Current,
                player.Stamina.Current,
                player.Mana.Current,
                shareLoot,
                player.Name);
        }

        public static Library.FellowshipLock ToDefinition(this FellowshipLockData data, string name)
        {
            return new Library.FellowshipLock(name, data.Unknown_1, data.Unknown_2, data.Unknown_3, data.Timestamp, data.Sequence);
        }

        public static Library.Enchantment ToDefinition(this Enchantment enchantment)
        {
            return new Library.Enchantment(
                enchantment.SpellID,
                // this line is to force vitae to be layer 0 to match retail pcaps. We save it as layer 1 to make EF Core happy.
                enchantment.SpellID == (ushort)SpellId.Vitae ? (ushort)0 : enchantment.Layer,
                (SpellCategory)enchantment.SpellCategory,
                enchantment.PowerLevel,
                enchantment.StartTime,
                enchantment.Duration,
                enchantment.CasterGuid,
                enchantment.DegradeModifier,
                enchantment.DegradeLimit,
                enchantment.LastTimeDegraded,       // always 0 / spell economy?
                enchantment.StatModType,
                enchantment.StatModKey,
                enchantment.StatModValue,
                enchantment.HasSpellSetID != 0 ? enchantment.SpellSetID : null);
        }

        public static Library.EnchantmentRegistry ToDefinition(this EnchantmentRegistry registry)
        {
            List<Library.Enchantment> Get(EnchantmentMask category)
            {
                return (registry.EnchantmentMask & category) != 0 ? registry.Enchantments[category].ConvertAll(e => e.ToDefinition()) : null;
            }

            return new Library.EnchantmentRegistry
            {
                Multiplicative = Get(EnchantmentMask.Multiplicative),
                Additive = Get(EnchantmentMask.Additive),
                Cooldowns = Get(EnchantmentMask.Cooldown),
                Vitae = (registry.EnchantmentMask & EnchantmentMask.Vitae) != 0 ? registry.Enchantments[EnchantmentMask.Vitae][0].ToDefinition() : null,
            };
        }

        public static Library.LayeredSpell ToDefinition(this LayeredSpell spell)
        {
            return new Library.LayeredSpell(spell.SpellId, spell.Layer);
        }

        public static Library.LayeredSpell ToLayeredSpell(this PropertiesEnchantmentRegistry enchantment)
        {
            return new Library.LayeredSpell((ushort)enchantment.SpellId, enchantment.LayerId);
        }

        public static Library.HouseAccess ToDefinition(this HouseAccess access)
        {
            return new Library.HouseAccess(
                access.Bitmask,
                access.MonarchID.Full,
                access.GuestList.ToTable(64, (guid, guest) => new Library.HouseAccessGuest(guid.Full, guest.ItemStoragePermission, guest.GuestName)),
                access.Roommates.ConvertAll(guid => guid.Full));
        }

        public static Library.HouseRestrictions ToDefinition(this RestrictionDB restrictions)
        {
            return new Library.HouseRestrictions(
                Convert.ToUInt32(restrictions.OpenStatus),
                restrictions.MonarchID.Full,
                restrictions.Table.OrderBy(g => g.Key, restrictionComparer).Select(g => new Library.HouseGuest(g.Key.Full, g.Value != 0)).ToList());
        }

        public static Library.HouseData ToDefinition(this HouseData data)
        {
            return new Library.HouseData(data.BuyTime, data.RentTime, data.Type, data.MaintenanceFree, data.Buy.ToDefinition(), data.Rent.ToDefinition(), data.Position.ToDefinition());
        }

        public static Library.HouseProfile ToDefinition(this HouseProfile profile)
        {
            return new Library.HouseProfile(
                profile.DwellingID,
                profile.OwnerID.Full,
                profile.Bitmask,
                profile.MinLevel,
                profile.MaxLevel,
                profile.MinAllegRank,
                profile.MaxAllegRank,
                profile.MaintenanceFree,
                profile.Type,
                profile.OwnerName,
                profile.Buy.ToDefinition(),
                profile.Rent.ToDefinition());
        }

        private static List<Library.HousePayment> ToDefinition(this List<HousePayment> payments)
        {
            return payments?.ConvertAll(p => new Library.HousePayment(p.Num, p.Paid, p.WeenieID, p.Name, p.PluralName));
        }

        public static Library.SalvageResult ToDefinition(this SalvageResult result)
        {
            return new Library.SalvageResult(result.MaterialType, result.Workmanship, result.Units);
        }

        public static Library.Shortcut ToDefinition(this Shortcut shortcut)
        {
            return new Library.Shortcut(shortcut.Index, shortcut.ObjectId, shortcut.Spell.SpellId | (uint)shortcut.Spell.Layer << 16);
        }

        public static Library.SquelchList ToDefinition(this SquelchDB squelches)
        {
            return new Library.SquelchList(
                null,   // this part of the structure is always empty in retail pcaps, even with account squelches
                squelches.CharactersPlus.ToTable(32, (guid, info) => new Library.SquelchedCharacter(guid, info.ToDefinition())),
                squelches.Globals.ToDefinition());
        }

        public static Library.SquelchInfo ToDefinition(this SquelchInfo info)
        {
            return new Library.SquelchInfo(info.Filters.ConvertAll(filter => (uint)filter), info.PlayerName, info.Account);
        }

        public static Messages.GameEvents.GameEventIdentifyObjectResponse ToDefinition(this AppraiseInfo info, uint objectId)
        {
            bool Has(IdentifyResponseFlags flag) => (info.Flags & flag) != 0;

            return new Messages.GameEvents.GameEventIdentifyObjectResponse
            {
                ObjectId = objectId,
                Success = info.Success,
                Ints = Has(IdentifyResponseFlags.IntStatsTable) ? info.PropertiesInt.ToTable(16, (property, value) => new Library.IntPropertyValue(property, value)) : null,
                Int64s = Has(IdentifyResponseFlags.Int64StatsTable) ? info.PropertiesInt64.ToTable(8, (property, value) => new Library.Int64PropertyValue(property, value)) : null,
                Bools = Has(IdentifyResponseFlags.BoolStatsTable) ? info.PropertiesBool.ToTable(8, (property, value) => new Library.BoolPropertyValue(property, value)) : null,
                Floats = Has(IdentifyResponseFlags.FloatStatsTable) ? info.PropertiesFloat.ToTable(8, (property, value) => new Library.FloatPropertyValue(property, value)) : null,
                Strings = Has(IdentifyResponseFlags.StringStatsTable) ? info.PropertiesString.ToTable(8, (property, value) => new Library.StringPropertyValue(property, value)) : null,
                DataIds = Has(IdentifyResponseFlags.DidStatsTable) ? info.PropertiesDID.ToTable(8, (property, value) => new Library.DataIdPropertyValue(property, value)) : null,
                Spells = Has(IdentifyResponseFlags.SpellBook) ? info.SpellBook : null,
                Armor = Has(IdentifyResponseFlags.ArmorProfile) ? info.ArmorProfile.ToDefinition() : null,
                Creature = Has(IdentifyResponseFlags.CreatureProfile) ? info.CreatureProfile.ToDefinition() : null,
                Weapon = Has(IdentifyResponseFlags.WeaponProfile) ? info.WeaponProfile.ToDefinition() : null,
                Hook = Has(IdentifyResponseFlags.HookProfile) ? info.HookProfile.ToDefinition() : null,
                ArmorEnchantments = Has(IdentifyResponseFlags.ArmorEnchantmentBitfield) ? new Library.ArmorHighlight((Messages.ArmorMask)info.ArmorHighlight, (Messages.ArmorMask)info.ArmorColor) : null,
                WeaponEnchantments = Has(IdentifyResponseFlags.WeaponEnchantmentBitfield) ? new Library.WeaponHighlight((Messages.WeaponMask)info.WeaponHighlight, (Messages.WeaponMask)info.WeaponColor) : null,
                ResistEnchantments = Has(IdentifyResponseFlags.ResistEnchantmentBitfield) ? new Library.ResistHighlight((Messages.ResistMask)info.ResistHighlight, (Messages.ResistMask)info.ResistColor) : null,
                ArmorLevels = Has(IdentifyResponseFlags.ArmorLevels) ? info.ArmorLevels.ToDefinition() : null,
            };
        }

        public static Library.ArmorProfile ToDefinition(this ArmorProfile profile)
        {
            return new Library.ArmorProfile(
                profile.SlashingProtection,
                profile.PiercingProtection,
                profile.BludgeoningProtection,
                profile.ColdProtection,
                profile.FireProtection,
                profile.AcidProtection,
                profile.NetherProtection,
                profile.LightningProtection);
        }

        public static Library.CreatureProfile ToDefinition(this CreatureProfile profile)
        {
            Library.CreatureAttributes? attributes = null;
            Library.AttributeHighlight? highlight = null;

            if ((profile.Flags & CreatureProfileFlags.ShowAttributes) != 0)
            {
                attributes = new Library.CreatureAttributes(
                    profile.Strength,
                    profile.Endurance,
                    profile.Quickness,
                    profile.Coordination,
                    profile.Focus,
                    profile.Self,
                    profile.Stamina,
                    profile.Mana,
                    profile.StaminaMax,
                    profile.ManaMax);
            }

            if ((profile.Flags & CreatureProfileFlags.HasBuffsDebuffs) != 0)
                highlight = new Library.AttributeHighlight((Messages.AttributeMask)profile.AttributeHighlights, (Messages.AttributeMask)profile.AttributeColors);

            return new Library.CreatureProfile(profile.Health, profile.HealthMax, attributes, highlight);
        }

        public static Library.WeaponProfile ToDefinition(this WeaponProfile profile)
        {
            return new Library.WeaponProfile(
                profile.DamageType,
                profile.WeaponTime,
                profile.WeaponSkill,
                profile.Damage,
                profile.DamageVariance,
                profile.DamageMod,
                profile.WeaponLength,
                profile.MaxVelocity,
                profile.WeaponOffense,
                profile.MaxVelocityEstimated);
        }

        public static Library.HookProfile ToDefinition(this HookProfile profile)
        {
            return new Library.HookProfile((Messages.HookFlags)profile.Flags, profile.ValidLocations, profile.AmmoType);
        }

        public static Library.BodyArmorLevels ToDefinition(this ArmorLevel levels)
        {
            return new Library.BodyArmorLevels(
                levels.Head,
                levels.Chest,
                levels.Abdomen,
                levels.UpperArm,
                levels.LowerArm,
                levels.Hand,
                levels.UpperLeg,
                levels.LowerLeg,
                levels.Foot);
        }
    }
}
