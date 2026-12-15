namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One of an account's characters, as the list of them shows it.<para />
    /// retail: CharacterIdentity::Pack
    /// </summary>
    /// <param name="SecondsGreyedOut">For how long the character has been marked to be deleted, in seconds. Zero when it is not.</param>
    public readonly record struct CharacterIdentity(uint Id, string Name, uint SecondsGreyedOut) : IMessageStructure<CharacterIdentity>
    {
        public static int MinSize => 10;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Id);
            writer.WriteString16(Name);
            writer.WriteUInt32(SecondsGreyedOut);
        }

        public static CharacterIdentity Read(ref MessageReader reader)
        {
            var id = reader.ReadUInt32();
            var name = reader.ReadString16();
            var secondsGreyedOut = reader.ReadUInt32();

            return new CharacterIdentity(id, name, secondsGreyedOut);
        }
    }
}
