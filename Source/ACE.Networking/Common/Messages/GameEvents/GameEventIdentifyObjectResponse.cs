using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What the player's character learns of an object by looking at it closely: the answer to an appraisal.<para />
    /// The server sends the parts that fit the object and how well the appraisal went. A part that is null is not sent,
    /// and the flags that tell the client which parts follow are made from which of them are set.<para />
    /// The entries of the tables are in the order that they are sent in.<para />
    /// retail: AppraisalProfile::Pack, AppraisalProfile::UnPack
    /// </summary>
    public readonly record struct GameEventIdentifyObjectResponse : IGameEvent<GameEventIdentifyObjectResponse>
    {
        public static GameEventType EventType => GameEventType.IdentifyObjectResponse;

        public uint ObjectId { get; init; }

        /// <summary>
        /// Whether the character's skill was enough to learn all that there is.
        /// </summary>
        public bool Success { get; init; }

        public IReadOnlyList<IntPropertyValue> Ints { get; init; }

        public IReadOnlyList<Int64PropertyValue> Int64s { get; init; }

        public IReadOnlyList<BoolPropertyValue> Bools { get; init; }

        public IReadOnlyList<FloatPropertyValue> Floats { get; init; }

        public IReadOnlyList<StringPropertyValue> Strings { get; init; }

        public IReadOnlyList<DataIdPropertyValue> DataIds { get; init; }

        /// <summary>
        /// The spells that the object has or knows.
        /// </summary>
        public IReadOnlyList<uint> Spells { get; init; }

        public ArmorProfile? Armor { get; init; }

        public CreatureProfile? Creature { get; init; }

        public WeaponProfile? Weapon { get; init; }

        public HookProfile? Hook { get; init; }

        public ArmorHighlight? ArmorEnchantments { get; init; }

        public WeaponHighlight? WeaponEnchantments { get; init; }

        public ResistHighlight? ResistEnchantments { get; init; }

        public BodyArmorLevels? ArmorLevels { get; init; }

        public void Write(ref MessageWriter writer)
        {
            var flags = IdentifyResponseFlags.None;

            if (Ints != null)
                flags |= IdentifyResponseFlags.IntStatsTable;

            if (Int64s != null)
                flags |= IdentifyResponseFlags.Int64StatsTable;

            if (Bools != null)
                flags |= IdentifyResponseFlags.BoolStatsTable;

            if (Floats != null)
                flags |= IdentifyResponseFlags.FloatStatsTable;

            if (Strings != null)
                flags |= IdentifyResponseFlags.StringStatsTable;

            if (DataIds != null)
                flags |= IdentifyResponseFlags.DidStatsTable;

            if (Spells != null)
                flags |= IdentifyResponseFlags.SpellBook;

            if (Armor != null)
                flags |= IdentifyResponseFlags.ArmorProfile;

            if (Creature != null)
                flags |= IdentifyResponseFlags.CreatureProfile;

            if (Weapon != null)
                flags |= IdentifyResponseFlags.WeaponProfile;

            if (Hook != null)
                flags |= IdentifyResponseFlags.HookProfile;

            if (ArmorEnchantments != null)
                flags |= IdentifyResponseFlags.ArmorEnchantmentBitfield;

            if (WeaponEnchantments != null)
                flags |= IdentifyResponseFlags.WeaponEnchantmentBitfield;

            if (ResistEnchantments != null)
                flags |= IdentifyResponseFlags.ResistEnchantmentBitfield;

            if (ArmorLevels != null)
                flags |= IdentifyResponseFlags.ArmorLevels;

            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)flags);
            writer.WriteUInt32((uint)(Success ? 1 : 0));

            if (Ints != null)
                writer.WriteTable(Ints, 16);

            if (Int64s != null)
                writer.WriteTable(Int64s, 8);

            if (Bools != null)
                writer.WriteTable(Bools, 8);

            if (Floats != null)
                writer.WriteTable(Floats, 8);

            if (Strings != null)
                writer.WriteTable(Strings, 8);

            if (DataIds != null)
                writer.WriteTable(DataIds, 8);

            if (Spells != null)
                writer.WriteUInt32List(Spells);

            if (Armor != null)
                Armor.GetValueOrDefault().Write(ref writer);

            if (Creature != null)
                Creature.GetValueOrDefault().Write(ref writer);

            if (Weapon != null)
                Weapon.GetValueOrDefault().Write(ref writer);

            if (Hook != null)
                Hook.GetValueOrDefault().Write(ref writer);

            if (ArmorEnchantments != null)
                ArmorEnchantments.GetValueOrDefault().Write(ref writer);

            if (WeaponEnchantments != null)
                WeaponEnchantments.GetValueOrDefault().Write(ref writer);

            if (ResistEnchantments != null)
                ResistEnchantments.GetValueOrDefault().Write(ref writer);

            if (ArmorLevels != null)
                ArmorLevels.GetValueOrDefault().Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventIdentifyObjectResponse message)
        {
            var objectId = reader.ReadUInt32();
            var flags = (IdentifyResponseFlags)reader.ReadUInt32();
            var success = reader.ReadUInt32() != 0;

            IReadOnlyList<IntPropertyValue> ints = (flags & IdentifyResponseFlags.IntStatsTable) != 0 ? reader.ReadTable<IntPropertyValue>() : null;
            IReadOnlyList<Int64PropertyValue> int64s = (flags & IdentifyResponseFlags.Int64StatsTable) != 0 ? reader.ReadTable<Int64PropertyValue>() : null;
            IReadOnlyList<BoolPropertyValue> bools = (flags & IdentifyResponseFlags.BoolStatsTable) != 0 ? reader.ReadTable<BoolPropertyValue>() : null;
            IReadOnlyList<FloatPropertyValue> floats = (flags & IdentifyResponseFlags.FloatStatsTable) != 0 ? reader.ReadTable<FloatPropertyValue>() : null;
            IReadOnlyList<StringPropertyValue> strings = (flags & IdentifyResponseFlags.StringStatsTable) != 0 ? reader.ReadTable<StringPropertyValue>() : null;
            IReadOnlyList<DataIdPropertyValue> dataIds = (flags & IdentifyResponseFlags.DidStatsTable) != 0 ? reader.ReadTable<DataIdPropertyValue>() : null;
            IReadOnlyList<uint> spells = (flags & IdentifyResponseFlags.SpellBook) != 0 ? reader.ReadUInt32List() : null;
            ArmorProfile? armor = (flags & IdentifyResponseFlags.ArmorProfile) != 0 ? ArmorProfile.Read(ref reader) : null;
            CreatureProfile? creature = (flags & IdentifyResponseFlags.CreatureProfile) != 0 ? CreatureProfile.Read(ref reader) : null;
            WeaponProfile? weapon = (flags & IdentifyResponseFlags.WeaponProfile) != 0 ? WeaponProfile.Read(ref reader) : null;
            HookProfile? hook = (flags & IdentifyResponseFlags.HookProfile) != 0 ? HookProfile.Read(ref reader) : null;
            ArmorHighlight? armorEnchantments = (flags & IdentifyResponseFlags.ArmorEnchantmentBitfield) != 0 ? ArmorHighlight.Read(ref reader) : null;
            WeaponHighlight? weaponEnchantments = (flags & IdentifyResponseFlags.WeaponEnchantmentBitfield) != 0 ? WeaponHighlight.Read(ref reader) : null;
            ResistHighlight? resistEnchantments = (flags & IdentifyResponseFlags.ResistEnchantmentBitfield) != 0 ? ResistHighlight.Read(ref reader) : null;
            BodyArmorLevels? armorLevels = (flags & IdentifyResponseFlags.ArmorLevels) != 0 ? BodyArmorLevels.Read(ref reader) : null;

            message = new GameEventIdentifyObjectResponse
            {
                ObjectId = objectId,
                Success = success,
                Ints = ints,
                Int64s = int64s,
                Bools = bools,
                Floats = floats,
                Strings = strings,
                DataIds = dataIds,
                Spells = spells,
                Armor = armor,
                Creature = creature,
                Weapon = weapon,
                Hook = hook,
                ArmorEnchantments = armorEnchantments,
                WeaponEnchantments = weaponEnchantments,
                ResistEnchantments = resistEnchantments,
                ArmorLevels = armorLevels,
            };

            return !reader.Failed;
        }
    }
}
