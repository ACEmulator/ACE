using System;
using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The settings of a player's character and the layout of its interface, which the server keeps for the client.
    /// The client sends them when they change, and the server sends them back when the character enters the world.<para />
    /// A value that is null is not sent, and the flags that say which follow are made from which of them are set.<para />
    /// retail: PlayerModule::Pack, PlayerModule::UnPack
    /// </summary>
    public readonly record struct PlayerOptions : IMessageStructure<PlayerOptions>
    {
        /// <summary>
        /// What the retail client takes for <see cref="SpellbookFilters"/> when none are sent.
        /// </summary>
        public const uint DefaultSpellbookFilters = 0x3FFF;

        /// <summary>
        /// What the last retail client (11.6096) takes for <see cref="Options2"/> when none are sent:
        /// 0x00948700 as the client of 2013 did, and <see cref="CharacterOptions2.HearPKDeath"/>, which it added.<para />
        /// retail: PlayerModule::PlayerModule, PlayerModule::UnPack
        /// </summary>
        public const CharacterOptions2 DefaultOptions2 = (CharacterOptions2)0x02948700;

        // The size of the table of components as retail sent it. A reader doesn't use it.
        private const ushort DesiredComponentBuckets = 256;

        public static int MinSize => 12;

        public CharacterOptions1 Options1 { get; init; }

        public IReadOnlyList<Shortcut> Shortcuts { get; init; }

        /// <summary>
        /// The spells on each tab of the spell bar: the spell in the low 16 bits and its layer in the high 16.<para />
        /// There are 1, 5, 7 or 8 tabs, and 8 in all that the retail client and server sent at the end. Null is sent as one tab without spells.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<uint>> SpellBars { get; init; }

        public IReadOnlyList<DesiredComponent> DesiredComponents { get; init; }

        /// <summary>
        /// The kinds of spells that the spell book shows. The retail client always sends them.
        /// </summary>
        public uint? SpellbookFilters { get; init; }

        /// <summary>
        /// The retail client always sends them.
        /// </summary>
        public CharacterOptions2? Options2 { get; init; }

        /// <summary>
        /// The format of the times in the chat window, as older clients sent it. The retail client of the end keeps it in <see cref="Generic"/>.
        /// </summary>
        public string TimestampFormat { get; init; }

        public GenericQualities? Generic { get; init; }

        /// <summary>
        /// Where the retail client's windows are and how they look, in the format of the client's own archives. Empty when there are none.<para />
        /// A server keeps them as they are and sends them back. They are read only as far as it takes to find where they end,
        /// and the padding that the client sent after them may be among them.
        /// </summary>
        public ReadOnlyMemory<byte> GameplayOptions { get; init; }

        /// <exception cref="ArgumentException">The number of tabs of the spell bar is not 1, 5, 7 or 8.</exception>
        public void Write(ref MessageWriter writer)
        {
            var bars = SpellBars?.Count ?? 0;
            CharacterOptionDataFlag flags;

            switch (bars)
            {
                case 0:
                case 1:
                    flags = 0;
                    break;

                case 5:
                    flags = CharacterOptionDataFlag.MultiSpellList;
                    break;

                case 7:
                    flags = CharacterOptionDataFlag.ExtendedMultiSpellLists;
                    break;

                case 8:
                    flags = CharacterOptionDataFlag.SpellLists8;
                    break;

                default:
                    throw new ArgumentException($"A spell bar is sent with 1, 5, 7 or 8 tabs, and not with {bars}.");
            }

            if (Shortcuts != null)
                flags |= CharacterOptionDataFlag.Shortcut;

            if (DesiredComponents != null)
                flags |= CharacterOptionDataFlag.DesiredComps;

            if (SpellbookFilters != null)
                flags |= CharacterOptionDataFlag.SpellbookFilters;

            if (Options2 != null)
                flags |= CharacterOptionDataFlag.CharacterOptions2;

            if (TimestampFormat != null)
                flags |= CharacterOptionDataFlag.TimestampFormat;

            if (Generic != null)
                flags |= CharacterOptionDataFlag.GenericQualitiesData;

            if (!GameplayOptions.IsEmpty)
                flags |= CharacterOptionDataFlag.GameplayOptions;

            writer.WriteUInt32((uint)flags);
            writer.WriteUInt32((uint)Options1);

            if (Shortcuts != null)
                writer.WriteList(Shortcuts);

            if (bars == 0)
                writer.WriteUInt32(0);

            for (var i = 0; i < bars; i++)
                writer.WriteUInt32List(SpellBars[i]);

            if (DesiredComponents != null)
                writer.WriteTable(DesiredComponents, DesiredComponentBuckets);

            if (SpellbookFilters != null)
                writer.WriteUInt32(SpellbookFilters.GetValueOrDefault());

            if (Options2 != null)
                writer.WriteUInt32((uint)Options2.GetValueOrDefault());

            if (TimestampFormat != null)
                writer.WriteString16(TimestampFormat);

            if (Generic != null)
                Generic.GetValueOrDefault().Write(ref writer);

            if (!GameplayOptions.IsEmpty)
                writer.WriteBytes(GameplayOptions.Span);

            writer.Align();
        }

        public static PlayerOptions Read(ref MessageReader reader)
        {
            var flags = (CharacterOptionDataFlag)reader.ReadUInt32();
            var options1 = (CharacterOptions1)reader.ReadUInt32();

            IReadOnlyList<Shortcut> shortcuts = (flags & CharacterOptionDataFlag.Shortcut) != 0 ? reader.ReadList<Shortcut>() : null;

            // The first tab is always sent, and the flags say how many follow it. The client looks at them in this order.
            var bars = 1;

            if ((flags & CharacterOptionDataFlag.MultiSpellList) != 0)
                bars = 5;
            else if ((flags & CharacterOptionDataFlag.ExtendedMultiSpellLists) != 0)
                bars = 7;
            else if ((flags & CharacterOptionDataFlag.SpellLists8) != 0)
                bars = 8;

            var spellBars = new IReadOnlyList<uint>[bars];

            for (var i = 0; i < spellBars.Length; i++)
                spellBars[i] = reader.ReadUInt32List();

            IReadOnlyList<DesiredComponent> desiredComponents = (flags & CharacterOptionDataFlag.DesiredComps) != 0 ? reader.ReadTable<DesiredComponent>() : null;
            uint? spellbookFilters = (flags & CharacterOptionDataFlag.SpellbookFilters) != 0 ? reader.ReadUInt32() : null;
            CharacterOptions2? options2 = (flags & CharacterOptionDataFlag.CharacterOptions2) != 0 ? (CharacterOptions2)reader.ReadUInt32() : null;
            var timestampFormat = (flags & CharacterOptionDataFlag.TimestampFormat) != 0 ? reader.ReadString16() : null;
            GenericQualities? generic = (flags & CharacterOptionDataFlag.GenericQualitiesData) != 0 ? GenericQualities.Read(ref reader) : null;

            var gameplayOptions = ReadOnlyMemory<byte>.Empty;

            if ((flags & CharacterOptionDataFlag.GameplayOptions) != 0)
            {
                var measure = reader;

                GameplayOptionsFormat.Skip(ref measure);

                if (measure.Failed)
                    reader.Fail();
                else
                    gameplayOptions = reader.ReadBytes(measure.Position - reader.Position);
            }

            reader.Align();

            return new PlayerOptions
            {
                Options1 = options1,
                Shortcuts = shortcuts,
                SpellBars = spellBars,
                DesiredComponents = desiredComponents,
                SpellbookFilters = spellbookFilters,
                Options2 = options2,
                TimestampFormat = timestampFormat,
                Generic = generic,
                GameplayOptions = gameplayOptions,
            };
        }
    }
}
