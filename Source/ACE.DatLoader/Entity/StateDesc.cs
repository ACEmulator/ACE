using ACE.Entity.Enum;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace ACE.DatLoader.Entity
{
    public class StateDesc : IUnpackable, IPackable
    {

        // Enum name for the StateId can be looked up in EnumMapper file 0x2200001C
        public uint StateId { get; set; }
        public bool PassToChildren { get; set; }
        public IncorporationFlags UiIncorporationFlags { get; set; }
        public Dictionary<uint, BaseProperty> Properties { get; set; } = new Dictionary<uint, BaseProperty>();
        public byte PropertiesBucketSizeIndex { get; set; }
        public List<MediaDesc> Media { get; set; } = new List<MediaDesc>();

        public virtual void Unpack(BinaryReader reader)
        {
            StateId = reader.ReadUInt32();
            PassToChildren = reader.ReadBoolean();
            UiIncorporationFlags = (IncorporationFlags)reader.ReadUInt32();

            PropertiesBucketSizeIndex = reader.ReadByte();
            var totalObjects = reader.ReadCompressedUInt32();
            for (int i = 0; i < totalObjects; i++)
            {
                var key = reader.ReadUInt32();

                var item = new BaseProperty();
                item.Unpack(reader);
                Properties.Add(key, item);
            }

            var totalMedia = reader.ReadByte();
            for(var i  = 0; i < totalMedia; i++)
            {
                var item = new MediaDesc();
                item.Unpack(reader);
                Media.Add(item);
            }
        }

        public virtual void Pack(BinaryWriter writer)
        {
            writer.Write(StateId);
            writer.Write(PassToChildren);
            writer.Write((uint)UiIncorporationFlags);

            writer.Write(PropertiesBucketSizeIndex);
            Properties.PackSmartArray(writer);

            writer.Write((byte)Media.Count);
            Media.PackItems(writer);
        }

    }
}
