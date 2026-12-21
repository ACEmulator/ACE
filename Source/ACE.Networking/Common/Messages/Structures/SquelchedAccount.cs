namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An account that the player does not want to hear. Retail servers sent none.
    /// </summary>
    public readonly record struct SquelchedAccount(string Name, uint Value) : IMessageStructure<SquelchedAccount>
    {
        public static int MinSize => 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Name);
            writer.WriteUInt32(Value);
        }

        public static SquelchedAccount Read(ref MessageReader reader)
        {
            var name = reader.ReadString16();
            var value = reader.ReadUInt32();

            return new SquelchedAccount(name, value);
        }
    }
}
