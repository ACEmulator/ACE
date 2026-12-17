using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Everyone that a player does not want to hear.<para />
    /// retail: SquelchDB::Pack, SquelchDB::UnPack
    /// </summary>
    /// <param name="Globals">What is not heard from anyone.</param>
    public readonly record struct SquelchList(
        IReadOnlyList<SquelchedAccount> Accounts,
        IReadOnlyList<SquelchedCharacter> Characters,
        SquelchInfo Globals) : IMessageStructure<SquelchList>
    {
        // Retail servers sent the table of characters with 32 in two lists of three and with 128, the size of the client's own, in the others
        private const ushort Buckets = 32;

        public static int MinSize => 20;

        public void Write(ref MessageWriter writer)
        {
            // Retail servers sent the table of accounts empty and without buckets. With entries it needs them, or the client refuses the list.
            writer.WriteTable(Accounts, Accounts is { Count: > 0 } ? Buckets : (ushort)0);
            writer.WriteTable(Characters, Buckets);
            Globals.Write(ref writer);
        }

        public static SquelchList Read(ref MessageReader reader)
        {
            var accounts = reader.ReadTable<SquelchedAccount>();
            var characters = reader.ReadTable<SquelchedCharacter>();
            var globals = SquelchInfo.Read(ref reader);

            return new SquelchList(accounts, characters, globals);
        }
    }
}
