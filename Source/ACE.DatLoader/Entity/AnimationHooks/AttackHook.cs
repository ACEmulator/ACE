using System.IO;

namespace ACE.DatLoader.Entity.AnimationHooks
{
    public class AttackHook : AnimationHook
    {
        public AttackCone AttackCone { get; set; } = new AttackCone();

        public override void Unpack(BinaryReader reader)
        {
            base.Unpack(reader);

            AttackCone.Unpack(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            base.Pack(writer);

            AttackCone.Pack(writer);
        }
    }
}
