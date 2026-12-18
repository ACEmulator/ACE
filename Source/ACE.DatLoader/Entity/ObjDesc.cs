using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class ObjDesc : IUnpackable, IPackable
    {
        public uint PaletteID { get; set; }
        public List<SubPalette> SubPalettes { get; set; } = new List<SubPalette>();
        public List<TextureMapChange> TextureChanges { get; set; } = new List<TextureMapChange>();
        public List<AnimationPartChange> AnimPartChanges { get; set; } = new List<AnimationPartChange>();

        public void Unpack(BinaryReader reader)
        {
            reader.AlignBoundary();

            reader.ReadByte(); // ObjDesc always starts with 11.

            var numPalettes             = reader.ReadByte();
            var numTextureMapChanges    = reader.ReadByte();
            var numAnimPartChanges      = reader.ReadByte();

            if (numPalettes > 0)
                PaletteID = reader.ReadAsDataIDOfKnownType(0x04000000);

            SubPalettes.Unpack(reader, numPalettes);
            TextureChanges.Unpack(reader, numTextureMapChanges);
            AnimPartChanges.Unpack(reader, numAnimPartChanges);

            reader.AlignBoundary();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.AlignBoundary();

            writer.Write((byte)0x11);

            writer.Write((byte)SubPalettes.Count);
            writer.Write((byte)TextureChanges.Count);
            writer.Write((byte)AnimPartChanges.Count);

            if (SubPalettes.Count > 0)
                writer.WriteAsDataIDOfKnownType(PaletteID, 0x04000000);

            SubPalettes.PackItems(writer);
            TextureChanges.PackItems(writer);
            AnimPartChanges.PackItems(writer);

            writer.AlignBoundary();
        }
    }
}
