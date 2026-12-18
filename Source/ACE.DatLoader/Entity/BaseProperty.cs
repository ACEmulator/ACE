using ACE.Entity.Enum;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace ACE.DatLoader.Entity
{
    public class BaseProperty : IUnpackable, IPackable
    {
        // If this is in a collection/hashtable, this will actually match the key in that table.
        // The enum value of this can be looked up in MasterProperty
        public uint Id { get; set; } 

        public BasePropertyType PropertyType { get; set; } // This is read from the MasterProperty table

        // Depending on the PropertyType, one of these values will be populated
        public uint ValueEnum { get; set; }
        public bool ValueBool { get; set; }
        public uint ValueDataFile { get; set; }
        public float ValueFloat { get; set; }
        public StringInfo ValueString { get; set; }
        public uint ValueColor { get; set; }
        public List<BaseProperty> ValueArray { get; set; }
        public int ValueInt { get; set; }
        public Dictionary<uint, BaseProperty> ValueStruct { get; set; }
        public byte ValueStructBucketSizeIndex { get; set; }
        public Vector3 ValueVector { get; set; }
        public uint ValueBitfield32 { get; set; }
        public ulong ValueBitfield64 { get; set; }
        public uint ValueInstanceId { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            if (!DatManager.PortalDat.MasterProperty.m_properties.ContainsKey(Id))
                throw (new Exception("Unable to locate BaseProperty type in the MasterProperty table"));

            PropertyType = DatManager.PortalDat.MasterProperty.m_properties[Id].m_propertyType;
            switch(PropertyType)
            {
                case BasePropertyType.Enum:
                    ValueEnum = reader.ReadUInt32();
                    break;
                case BasePropertyType.Bool:
                    ValueBool = reader.ReadBoolean();
                    break;
                case BasePropertyType.DataFile:
                    ValueDataFile = reader.ReadUInt32();
                    break;
                case BasePropertyType.Float:
                    ValueFloat = reader.ReadSingle();
                    break;
                case BasePropertyType.StringInfo:
                    ValueString = new StringInfo();
                    ValueString.Unpack(reader);
                    break;
                case BasePropertyType.Color:
                    ValueColor = reader.ReadUInt32();
                    break;
                case BasePropertyType.Array:
                    ValueArray = new List<BaseProperty>();
                    ValueArray.Unpack(reader);
                    break;
                case BasePropertyType.Integer:
                    ValueInt = reader.ReadInt32();
                    break;
                case BasePropertyType.Struct:
                    ValueStruct = new Dictionary<uint, BaseProperty>();

                    // This packed list uses a little different format not handled in the unpackable extensions
                    ValueStructBucketSizeIndex = reader.ReadByte();
                    var totalObjects = reader.ReadCompressedUInt32();
                    for (int i = 0; i < totalObjects; i++)
                    {
                        var key = reader.ReadUInt32();

                        var item = new BaseProperty();
                        item.Unpack(reader);
                        ValueStruct.Add(key, item);
                    }
                    break;
                case BasePropertyType.String:
                    // No use cases in end-of-retail Dat files.
                    // While there are a couple of MasterProperty entries of this type, there are no BaseProperty entries that use them.
                    break;
                case BasePropertyType.Vector:
                    ValueVector = reader.ReadVector3();
                    break;
                case BasePropertyType.Bitfield32:
                    ValueBitfield32 = reader.ReadUInt32();
                    break;
                case BasePropertyType.Bitfield64:
                    ValueBitfield64 = reader.ReadUInt64();
                    break;
                case BasePropertyType.InstanceID:
                    ValueInstanceId = reader.ReadUInt32();
                    break;
                default:
                    // Should never hit this!
                    throw new NotImplementedException();
                    //break;
            }


        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Id);


            // The file doesn't hold the type: a reader finds it in the MasterProperty table, by Id.
            switch (PropertyType)
            {
                case BasePropertyType.Enum:
                    writer.Write(ValueEnum);
                    break;
                case BasePropertyType.Bool:
                    writer.Write(ValueBool);
                    break;
                case BasePropertyType.DataFile:
                    writer.Write(ValueDataFile);
                    break;
                case BasePropertyType.Float:
                    writer.Write(ValueFloat);
                    break;
                case BasePropertyType.StringInfo:
                    ValueString.Pack(writer);
                    break;
                case BasePropertyType.Color:
                    writer.Write(ValueColor);
                    break;
                case BasePropertyType.Array:
                    ValueArray.Pack(writer);
                    break;
                case BasePropertyType.Integer:
                    writer.Write(ValueInt);
                    break;
                case BasePropertyType.Struct:

                    writer.Write(ValueStructBucketSizeIndex);
                    ValueStruct.PackSmartArray(writer);
                    break;
                case BasePropertyType.String:
                    break;
                case BasePropertyType.Vector:
                    writer.WriteVector3(ValueVector);
                    break;
                case BasePropertyType.Bitfield32:
                    writer.Write(ValueBitfield32);
                    break;
                case BasePropertyType.Bitfield64:
                    writer.Write(ValueBitfield64);
                    break;
                case BasePropertyType.InstanceID:
                    writer.Write(ValueInstanceId);
                    break;
                default:
                    throw new NotImplementedException();
            }
        }
    }
}
