using System.IO;

namespace ACE.DatLoader.Entity
{
    public class LocationType : IUnpackable, IPackable
    {
        public int PartId { get; set; }
        public Frame Frame { get; set; } = new Frame();

        public void Unpack(BinaryReader reader)
        {
            PartId = reader.ReadInt32();
            Frame.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(PartId);
            Frame.Pack(writer);
        }
    }
}
