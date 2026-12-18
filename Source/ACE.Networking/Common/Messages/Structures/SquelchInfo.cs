using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What is not heard from a character, or from everyone.<para />
    /// retail: SquelchInfo::Pack, SquelchInfo::UnPack
    /// </summary>
    /// <param name="Filters">The kinds of messages that are not heard, each a SquelchMask.</param>
    /// <param name="Name">The name of the character.</param>
    /// <param name="IsAccount">Whether every character of the account is squelched.</param>
    public readonly record struct SquelchInfo(IReadOnlyList<uint> Filters, string Name, bool IsAccount) : IMessageStructure<SquelchInfo>
    {
        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32List(Filters);
            writer.WriteString16(Name);
            writer.WriteUInt32((uint)(IsAccount ? 1 : 0));
        }

        public static SquelchInfo Read(ref MessageReader reader)
        {
            var filters = reader.ReadUInt32List();
            var name = reader.ReadString16();
            var isAccount = reader.ReadUInt32() != 0;

            return new SquelchInfo(filters, name, isAccount);
        }
    }
}
