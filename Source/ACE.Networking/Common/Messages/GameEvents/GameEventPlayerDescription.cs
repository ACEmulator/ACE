using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What only the player is told of their character: its properties, attributes, skills, spells and settings, and what it carries and wears.
    /// The server sends it when the character enters the world.<para />
    /// A part that is null is not sent, and the flags that tell the client which parts follow are made from which of them are set.
    /// The entries of the tables are in the order that they are sent in.<para />
    /// A creature can have parts that no server sends for a player, and a description with one of them is refused.<para />
    /// retail: CACQualities::Pack, CACQualities::UnPack, CBaseQualities::UnPack, PlayerModule::UnPack
    /// </summary>
    public readonly record struct GameEventPlayerDescription : IGameEvent<GameEventPlayerDescription>
    {
        private const uint CharacterParts = 0x001 | 0x002 | 0x100 | 0x200;

        public static GameEventType EventType => GameEventType.PlayerDescription;

        public WeenieType WeenieType { get; init; }

        public IReadOnlyList<IntPropertyValue> Ints { get; init; }

        public IReadOnlyList<Int64PropertyValue> Int64s { get; init; }

        public IReadOnlyList<BoolPropertyValue> Bools { get; init; }

        public IReadOnlyList<FloatPropertyValue> Floats { get; init; }

        public IReadOnlyList<StringPropertyValue> Strings { get; init; }

        public IReadOnlyList<DataIdPropertyValue> DataIds { get; init; }

        public IReadOnlyList<InstanceIdPropertyValue> InstanceIds { get; init; }

        public IReadOnlyList<PositionPropertyValue> Positions { get; init; }

        /// <summary>
        /// The weenie class of the character: 1 for a human, 43480 and 43481 for the two Olthoi that a player can be.
        /// The client makes its description of the character with it.<para />
        /// retail: the id of the CACQualities, which is a DBObj (CACQualities::CACQualities takes a wcid)
        /// </summary>
        public uint ClassId { get; init; }

        public AttributeSet? Attributes { get; init; }

        public IReadOnlyList<SkillState> Skills { get; init; }

        /// <summary>
        /// The spells that the character knows.
        /// </summary>
        public IReadOnlyList<SpellBookPage> Spells { get; init; }

        /// <summary>
        /// What acts on the character.
        /// </summary>
        public EnchantmentRegistry? Enchantments { get; init; }

        public PlayerOptions Options { get; init; }

        /// <summary>
        /// What the character carries in its main pack, and its side packs themselves.
        /// </summary>
        public IReadOnlyList<ContentProfile> Inventory { get; init; }

        /// <summary>
        /// What the character wears and wields.
        /// </summary>
        public IReadOnlyList<InventoryPlacement> Equipped { get; init; }

        public void Write(ref MessageWriter writer)
        {
            uint properties = 0;

            if (Ints != null)
                properties |= 0x01;

            if (Int64s != null)
                properties |= 0x80;

            if (Bools != null)
                properties |= 0x02;

            if (Floats != null)
                properties |= 0x04;

            if (Strings != null)
                properties |= 0x10;

            if (DataIds != null)
                properties |= 0x08;

            if (InstanceIds != null)
                properties |= 0x40;

            if (Positions != null)
                properties |= 0x20;

            writer.WriteUInt32(properties);
            writer.WriteUInt32((uint)WeenieType);

            if (Ints != null)
                writer.WriteTable(Ints, 64);

            if (Int64s != null)
                writer.WriteTable(Int64s, 64);

            if (Bools != null)
                writer.WriteTable(Bools, 32);

            if (Floats != null)
                writer.WriteTable(Floats, 32);

            if (Strings != null)
                writer.WriteTable(Strings, 16);

            if (DataIds != null)
                writer.WriteTable(DataIds, 32);

            if (InstanceIds != null)
                writer.WriteTable(InstanceIds, 32);

            if (Positions != null)
                writer.WriteTable(Positions, 16);

            uint parts = 0;

            if (Attributes != null)
                parts |= 0x001;

            if (Skills != null)
                parts |= 0x002;

            if (Spells != null)
                parts |= 0x100;

            if (Enchantments != null)
                parts |= 0x200;

            writer.WriteUInt32(parts);
            writer.WriteUInt32(ClassId);

            if (Attributes != null)
                Attributes.GetValueOrDefault().Write(ref writer);

            if (Skills != null)
                writer.WriteTable(Skills, 32);

            if (Spells != null)
                writer.WriteTable(Spells, 64);

            if (Enchantments != null)
                Enchantments.GetValueOrDefault().Write(ref writer);

            Options.Write(ref writer);
            writer.WriteList(Inventory);
            writer.WriteList(Equipped);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventPlayerDescription message)
        {
            var properties = reader.ReadUInt32();
            var weenieType = (WeenieType)reader.ReadUInt32();

            IReadOnlyList<IntPropertyValue> ints = (properties & 0x01) != 0 ? reader.ReadTable<IntPropertyValue>() : null;
            IReadOnlyList<Int64PropertyValue> int64s = (properties & 0x80) != 0 ? reader.ReadTable<Int64PropertyValue>() : null;
            IReadOnlyList<BoolPropertyValue> bools = (properties & 0x02) != 0 ? reader.ReadTable<BoolPropertyValue>() : null;
            IReadOnlyList<FloatPropertyValue> floats = (properties & 0x04) != 0 ? reader.ReadTable<FloatPropertyValue>() : null;
            IReadOnlyList<StringPropertyValue> strings = (properties & 0x10) != 0 ? reader.ReadTable<StringPropertyValue>() : null;
            IReadOnlyList<DataIdPropertyValue> dataIds = (properties & 0x08) != 0 ? reader.ReadTable<DataIdPropertyValue>() : null;
            IReadOnlyList<InstanceIdPropertyValue> instanceIds = (properties & 0x40) != 0 ? reader.ReadTable<InstanceIdPropertyValue>() : null;
            IReadOnlyList<PositionPropertyValue> positions = (properties & 0x20) != 0 ? reader.ReadTable<PositionPropertyValue>() : null;

            var parts = reader.ReadUInt32();
            var classId = reader.ReadUInt32();

            if ((parts & ~CharacterParts) != 0)
                reader.Fail();

            AttributeSet? attributes = (parts & 0x001) != 0 ? AttributeSet.Read(ref reader) : null;
            IReadOnlyList<SkillState> skills = (parts & 0x002) != 0 ? reader.ReadTable<SkillState>() : null;
            IReadOnlyList<SpellBookPage> spells = (parts & 0x100) != 0 ? reader.ReadTable<SpellBookPage>() : null;
            EnchantmentRegistry? enchantments = (parts & 0x200) != 0 ? EnchantmentRegistry.Read(ref reader) : null;

            message = new GameEventPlayerDescription
            {
                WeenieType = weenieType,
                Ints = ints,
                Int64s = int64s,
                Bools = bools,
                Floats = floats,
                Strings = strings,
                DataIds = dataIds,
                InstanceIds = instanceIds,
                Positions = positions,
                ClassId = classId,
                Attributes = attributes,
                Skills = skills,
                Spells = spells,
                Enchantments = enchantments,
                Options = PlayerOptions.Read(ref reader),
                Inventory = reader.ReadList<ContentProfile>(),
                Equipped = reader.ReadList<InventoryPlacement>(),
            };

            return !reader.Failed;
        }
    }
}
