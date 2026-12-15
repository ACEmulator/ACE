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
        public static int MinSize => 20;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteTable(Accounts, 0);
            writer.WriteTable(Characters, 128);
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
