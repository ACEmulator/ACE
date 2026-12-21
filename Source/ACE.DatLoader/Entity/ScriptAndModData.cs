using System.IO;

namespace ACE.DatLoader.Entity
{
    public class ScriptAndModData : IUnpackable, IPackable
    {
        public float Mod { get; set; }
        public uint ScriptId { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Mod         = reader.ReadSingle();
            ScriptId    = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Mod);
            writer.Write(ScriptId);
        }
    }
}
