using System.IO;

namespace ACE.DatLoader.Entity
{
    public class UserBindingValue : IUnpackable, IPackable
    {
        public uint ActionClass { get; set; }

        // String hash from the StringTable
        public uint ActionName { get; set; }

        // String hash from the StringTable
        public uint Description { get; set; }

        public void Unpack(BinaryReader reader)
        {
            ActionClass = reader.ReadUInt32();
            ActionName = reader.ReadUInt32();
            Description = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(ActionClass);
            writer.Write(ActionName);
            writer.Write(Description);
        }
    }
}
