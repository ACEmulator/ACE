using System;
using System.IO;

namespace ACE.DatLoader.Entity.AnimationHooks
{
    public class ReplaceObjectHook : AnimationHook
    {
        public AnimationPartChange APChange { get; set; } = new AnimationPartChange();

        public override void Unpack(BinaryReader reader)
        {
            base.Unpack(reader);

            // The client reads a part change here as it does everywhere: one byte of part index, then the id.
            // The hook is the only one that does not end on a DWORD boundary, and the client aligns after every hook.
            APChange.Unpack(reader);
            reader.AlignBoundary();
        }

        public override void Pack(BinaryWriter writer)
        {
            base.Pack(writer);

            APChange.Pack(writer);
            writer.AlignBoundary();
        }
    }
}
