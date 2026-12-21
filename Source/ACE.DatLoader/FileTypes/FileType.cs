using System.IO;

namespace ACE.DatLoader.FileTypes
{
    public abstract class FileType : IUnpackable, IPackable
    {
        public uint Id { get; set; }

        public abstract void Unpack(BinaryReader reader);

        public abstract void Pack(BinaryWriter writer);
    }
}
