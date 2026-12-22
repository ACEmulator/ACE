using ACE.Entity.Enum;
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace ACE.DatLoader.Entity
{
    public class BasePropertyDesc : IUnpackable, IPackable
    {
        public uint m_propertyName { get; set; }
        public BasePropertyType m_propertyType { get; set; }
        public PropertyGroupName m_propertyGroup { get; set; }
        public uint m_propertyProvider { get; set; }
        public uint m_data { get; set; }
        public int unknown_int_1 { get; set; } // m_ePatchFlags in the client

        public bool has_default_value { get; set; } // Guessed Var Name based on usage
        public bool hasMax { get; set; } // Guessed Var Name based on usage
        public bool hasMin { get; set; } // Guessed Var Name based on usage
        public float minFloat { get; set; }
        public float maxFloat { get; set; }
        public int min { get; set; }
        public int max { get; set; }

        // These are technically all extended BasePropertyValue types, e.g. BoolPropertyValue
        public bool defaultValueBool { get; set; }
        public uint defaultValueColor { get; set; }
        public Vector3 defaultValueVector { get; set; }
        public int defaultValueInt { get; set; }
        public float defaultValueFloat { get; set; }
        public uint defaultValueEnum { get; set; }
        public uint defaultValueDataFile { get; set; }

        public float m_fPredictionTimeout { get; set; }
        public PropertyInheritanceType m_inheritanceType { get; set; }
        public PropertyDatFileType m_datFileType { get; set; }
        public PropertyPropagationType m_propagationType { get; set; }
        public PropertyCachingType m_cachingType { get; set; }

        public bool m_bRequired { get; set; }
        public bool m_bReadOnly { get; set; }
        public bool m_bPropagateToChildren { get; set; }
        public bool m_bNoCheckpoint { get; set; }
        public bool m_bAbsoluteTimeStamp { get; set; }
        public bool m_bGroupable { get; set; }
        public bool m_bAllAvailable { get; set; } // Not in the file
        public bool m_bDoNotReplay { get; set; }
        public bool m_bRecorded { get; set; }
        public bool m_bToolOnly { get; set; } // Not in the file

        public Dictionary<uint, uint> m_availableProperties { get; set; } = new Dictionary<uint, uint>();
        public byte m_availablePropertiesBucketSizeIndex { get; set; }

        public void Unpack(BinaryReader reader)
        {
            // This is a reference to the m_emapper of the MasterProperty. It also matches the SmartArray key
            m_propertyName = reader.ReadUInt32();
            m_propertyType = (BasePropertyType)reader.ReadUInt32();
            m_propertyGroup = (PropertyGroupName)reader.ReadUInt32();
            m_propertyProvider = reader.ReadUInt32();
            m_data = reader.ReadUInt32();

            unknown_int_1 = reader.ReadInt32(); // Always 0

            has_default_value = reader.ReadBoolean();
            if (has_default_value)
            {
                switch (m_propertyType)
                {
                    // Note that these are the only default value types in the end-of-retail MasterProperty file.
                    // There are additional extended "BasePropertyValue" vars and handlers in the client
                    case BasePropertyType.Bool:
                        defaultValueBool = reader.ReadBoolean();
                        break;
                    case BasePropertyType.Color:
                        defaultValueColor = reader.ReadUInt32();
                        break;
                    case BasePropertyType.DataFile:
                        defaultValueDataFile = reader.ReadUInt32();
                        break;
                    case BasePropertyType.Enum:
                        defaultValueEnum = reader.ReadUInt32();
                        break;
                    case BasePropertyType.Float:
                        defaultValueFloat = reader.ReadSingle();
                        break;
                    case BasePropertyType.Integer:
                        defaultValueInt = reader.ReadInt32();
                        break;
                    case BasePropertyType.Vector:
                        defaultValueVector = reader.ReadVector3();
                        break;
                    default:
                        // Should never hit this!
                        throw new NotImplementedException();
                }
            }
            // The client (BasePropertyDesc::Serialize) stores the minimum before the maximum,
            // each behind its own presence flag.
            hasMin = reader.ReadBoolean();
            if (hasMin)
            {
                switch (m_propertyType)
                {
                    case BasePropertyType.Float:
                        minFloat = reader.ReadSingle();
                        break;
                    default:
                        min = reader.ReadInt32();
                        break;
                }
            }

            hasMax = reader.ReadBoolean();
            if (hasMax)
            {
                switch (m_propertyType)
                {
                    case BasePropertyType.Float:
                        maxFloat = reader.ReadSingle();
                        break;
                    default:
                        max = reader.ReadInt32();
                        break;
                }
            }

            m_fPredictionTimeout = reader.ReadSingle(); // const float Const_DefaultPredictedExpirationTime =  1.5; // idb
            m_inheritanceType = (PropertyInheritanceType)reader.ReadByte();
            m_datFileType = (PropertyDatFileType)reader.ReadByte();
            m_propagationType = (PropertyPropagationType)reader.ReadByte();
            m_cachingType = (PropertyCachingType)reader.ReadByte(); // Always 0

            // The order is the client's
            m_bRequired = reader.ReadBoolean();
            m_bReadOnly = reader.ReadBoolean(); // Always false
            m_bNoCheckpoint = reader.ReadBoolean();
            m_bRecorded = reader.ReadBoolean(); // Always false
            m_bDoNotReplay = reader.ReadBoolean(); // Always false
            m_bAbsoluteTimeStamp = reader.ReadBoolean(); // Always false
            m_bGroupable = reader.ReadBoolean(); // Always false
            m_bPropagateToChildren = reader.ReadBoolean(); // Always false

            m_availablePropertiesBucketSizeIndex = reader.ReadByte(); // Always 1
            var numItems = reader.ReadCompressedUInt32();
            for (var i = 0; i < numItems; i++)
            {
                m_availableProperties.Add(reader.ReadUInt32(), reader.ReadUInt32());
            }
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(m_propertyName);
            writer.Write((uint)m_propertyType);
            writer.Write((uint)m_propertyGroup);
            writer.Write(m_propertyProvider);
            writer.Write(m_data);

            writer.Write(unknown_int_1);

            writer.Write(has_default_value);
            if (has_default_value)
            {
                switch (m_propertyType)
                {
                    case BasePropertyType.Bool:
                        writer.Write(defaultValueBool);
                        break;
                    case BasePropertyType.Color:
                        writer.Write(defaultValueColor);
                        break;
                    case BasePropertyType.DataFile:
                        writer.Write(defaultValueDataFile);
                        break;
                    case BasePropertyType.Enum:
                        writer.Write(defaultValueEnum);
                        break;
                    case BasePropertyType.Float:
                        writer.Write(defaultValueFloat);
                        break;
                    case BasePropertyType.Integer:
                        writer.Write(defaultValueInt);
                        break;
                    case BasePropertyType.Vector:
                        writer.WriteVector3(defaultValueVector);
                        break;
                    default:
                        throw new NotImplementedException();
                }
            }
            writer.Write(hasMin);
            if (hasMin)
            {
                switch (m_propertyType)
                {
                    case BasePropertyType.Float:
                        writer.Write(minFloat);
                        break;
                    default:
                        writer.Write(min);
                        break;
                }
            }

            writer.Write(hasMax);
            if (hasMax)
            {
                switch (m_propertyType)
                {
                    case BasePropertyType.Float:
                        writer.Write(maxFloat);
                        break;
                    default:
                        writer.Write(max);
                        break;
                }
            }

            writer.Write(m_fPredictionTimeout);
            writer.Write((byte)m_inheritanceType);
            writer.Write((byte)m_datFileType);
            writer.Write((byte)m_propagationType);
            writer.Write((byte)m_cachingType);

            writer.Write(m_bRequired);
            writer.Write(m_bReadOnly);
            writer.Write(m_bNoCheckpoint);
            writer.Write(m_bRecorded);
            writer.Write(m_bDoNotReplay);
            writer.Write(m_bAbsoluteTimeStamp);
            writer.Write(m_bGroupable);
            writer.Write(m_bPropagateToChildren);

            writer.Write(m_availablePropertiesBucketSizeIndex);
            writer.WriteCompressedUInt32((uint)m_availableProperties.Count);
            foreach (var kvp in m_availableProperties)
            {
                writer.Write(kvp.Key);
                writer.Write(kvp.Value);
            }
        }

    }
}
