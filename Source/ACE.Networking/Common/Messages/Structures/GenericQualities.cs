using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Settings of a player that are kept by number, in a table for each kind of value. A table that is null is not sent,
    /// and the flags that say which follow are made from which of them are set.<para />
    /// The retail client keeps one value here: the text with number <see cref="TimestampFormat"/>.<para />
    /// retail: GenericQualitiesData::Pack, GenericQualitiesData::UnPack
    /// </summary>
    public readonly record struct GenericQualities : IMessageStructure<GenericQualities>
    {
        /// <summary>
        /// The number of the text that holds the format of the times in the chat window.
        /// </summary>
        public const uint TimestampFormat = 1;

        // The sizes that the retail client makes these tables with, and so sends (GenericQualitiesData::UnPack, GenericQualitiesData::SetString)
        private const ushort IntBuckets = 16;
        private const ushort Buckets = 8;

        private const uint IntFlag = 0x1;
        private const uint BoolFlag = 0x2;
        private const uint FloatFlag = 0x4;
        private const uint StringFlag = 0x8;

        public static int MinSize => 4;

        public IReadOnlyList<GenericIntValue> Ints { get; init; }

        public IReadOnlyList<GenericBoolValue> Bools { get; init; }

        public IReadOnlyList<GenericFloatValue> Floats { get; init; }

        public IReadOnlyList<GenericStringValue> Strings { get; init; }

        public void Write(ref MessageWriter writer)
        {
            uint flags = 0;

            if (Ints != null)
                flags |= IntFlag;

            if (Bools != null)
                flags |= BoolFlag;

            if (Floats != null)
                flags |= FloatFlag;

            if (Strings != null)
                flags |= StringFlag;

            writer.WriteUInt32(flags);

            if (Ints != null)
                writer.WriteTable(Ints, IntBuckets);

            if (Bools != null)
                writer.WriteTable(Bools, Buckets);

            if (Floats != null)
                writer.WriteTable(Floats, Buckets);

            if (Strings != null)
                writer.WriteTable(Strings, Buckets);
        }

        public static GenericQualities Read(ref MessageReader reader)
        {
            var flags = reader.ReadUInt32();

            if ((flags & ~(IntFlag | BoolFlag | FloatFlag | StringFlag)) != 0)
                reader.Fail();

            IReadOnlyList<GenericIntValue> ints = (flags & IntFlag) != 0 ? reader.ReadTable<GenericIntValue>() : null;
            IReadOnlyList<GenericBoolValue> bools = (flags & BoolFlag) != 0 ? reader.ReadTable<GenericBoolValue>() : null;
            IReadOnlyList<GenericFloatValue> floats = (flags & FloatFlag) != 0 ? reader.ReadTable<GenericFloatValue>() : null;
            IReadOnlyList<GenericStringValue> strings = (flags & StringFlag) != 0 ? reader.ReadTable<GenericStringValue>() : null;

            return new GenericQualities { Ints = ints, Bools = bools, Floats = floats, Strings = strings };
        }
    }
}
