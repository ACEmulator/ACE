using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// Position consists of a CellID + a Frame (Origin + Orientation)
    /// </summary>
    public class Position : IUnpackable, IPackable
    {
        public uint ObjCellID { get; set; }

        public Frame Frame { get; set; } = new Frame();

        public void Unpack(BinaryReader reader)
        {
            ObjCellID = reader.ReadUInt32();

            Frame.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(ObjCellID);

            Frame.Pack(writer);
        }
    }
}
