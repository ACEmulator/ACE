namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// How well a piece of armor protects against each kind of damage: what its armor level is multiplied by.<para />
    /// retail: ArmorProfile::Pack
    /// </summary>
    public readonly record struct ArmorProfile(
        float Slashing,
        float Piercing,
        float Bludgeoning,
        float Cold,
        float Fire,
        float Acid,
        float Nether,
        float Lightning) : IMessageStructure<ArmorProfile>
    {
        public static int MinSize => 32;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteSingle(Slashing);
            writer.WriteSingle(Piercing);
            writer.WriteSingle(Bludgeoning);
            writer.WriteSingle(Cold);
            writer.WriteSingle(Fire);
            writer.WriteSingle(Acid);
            writer.WriteSingle(Nether);
            writer.WriteSingle(Lightning);
        }

        public static ArmorProfile Read(ref MessageReader reader)
        {
            var slashing = reader.ReadSingle();
            var piercing = reader.ReadSingle();
            var bludgeoning = reader.ReadSingle();
            var cold = reader.ReadSingle();
            var fire = reader.ReadSingle();
            var acid = reader.ReadSingle();
            var nether = reader.ReadSingle();
            var lightning = reader.ReadSingle();

            return new ArmorProfile(slashing, piercing, bludgeoning, cold, fire, acid, nether, lightning);
        }
    }
}
