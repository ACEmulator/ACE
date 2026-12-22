using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class BuildInfo : IUnpackable, IPackable
    {
        /// <summary>
        /// 0x01 or 0x02 model of the building
        /// </summary>
        public uint ModelId { get; set; }

        /// <summary>
        /// specific @loc of the model
        /// </summary>
        public Frame Frame { get; set; } = new Frame();

        /// <summary>
        /// unsure what this is used for
        /// </summary>
        public uint NumLeaves { get; set; }

        /// <summary>
        /// portals are things like doors, windows, etc.
        /// </summary>
        public List<CBldPortal> Portals { get; set; } = new List<CBldPortal>();

        public void Unpack(BinaryReader reader)
        {
            ModelId = reader.ReadUInt32();

            Frame.Unpack(reader);

            NumLeaves = reader.ReadUInt32();

            Portals.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(ModelId);

            Frame.Pack(writer);

            writer.Write(NumLeaves);

            Portals.Pack(writer);
        }
    }
}
