namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The attributes of a creature, with its stamina and its mana.
    /// </summary>
    public readonly record struct CreatureAttributes(
        uint Strength,
        uint Endurance,
        uint Quickness,
        uint Coordination,
        uint Focus,
        uint Self,
        uint Stamina,
        uint Mana,
        uint MaxStamina,
        uint MaxMana) : IMessageStructure<CreatureAttributes>
    {
        public static int MinSize => 40;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Strength);
            writer.WriteUInt32(Endurance);
            writer.WriteUInt32(Quickness);
            writer.WriteUInt32(Coordination);
            writer.WriteUInt32(Focus);
            writer.WriteUInt32(Self);
            writer.WriteUInt32(Stamina);
            writer.WriteUInt32(Mana);
            writer.WriteUInt32(MaxStamina);
            writer.WriteUInt32(MaxMana);
        }

        public static CreatureAttributes Read(ref MessageReader reader)
        {
            var strength = reader.ReadUInt32();
            var endurance = reader.ReadUInt32();
            var quickness = reader.ReadUInt32();
            var coordination = reader.ReadUInt32();
            var focus = reader.ReadUInt32();
            var self = reader.ReadUInt32();
            var stamina = reader.ReadUInt32();
            var mana = reader.ReadUInt32();
            var maxStamina = reader.ReadUInt32();
            var maxMana = reader.ReadUInt32();

            return new CreatureAttributes(strength, endurance, quickness, coordination, focus, self, stamina, mana, maxStamina, maxMana);
        }
    }
}
