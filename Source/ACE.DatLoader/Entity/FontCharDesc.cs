using System.IO;

namespace ACE.DatLoader.Entity
{
    public class FontCharDesc : IUnpackable, IPackable
    {
        public ushort Unicode { get; set; }
        public ushort OffsetX { get; set; }
        public ushort OffsetY { get; set; }
        public byte Width { get; set; }
        public byte Height { get; set; }
        public byte HorizontalOffsetBefore { get; set; }
        public byte HorizontalOffsetAfter { get; set; }
        public byte VerticalOffsetBefore { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Unicode = reader.ReadUInt16();
            OffsetX = reader.ReadUInt16();
            OffsetY = reader.ReadUInt16();
            Width = reader.ReadByte();
            Height = reader.ReadByte();
            HorizontalOffsetBefore = reader.ReadByte();
            HorizontalOffsetAfter = reader.ReadByte();
            VerticalOffsetBefore = reader.ReadByte();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Unicode);
            writer.Write(OffsetX);
            writer.Write(OffsetY);
            writer.Write(Width);
            writer.Write(Height);
            writer.Write(HorizontalOffsetBefore);
            writer.Write(HorizontalOffsetAfter);
            writer.Write(VerticalOffsetBefore);
        }
    }
}
