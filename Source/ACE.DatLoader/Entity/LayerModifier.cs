using System;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public enum LayerModifierType : byte
    {
        UVTranslate = 1,
        UVRotate    = 2,
        UVScale     = 3,
        UVTransform = 4,
    }

    /// <summary>
    /// A change to the texture coordinates of a MaterialLayer. The client has one class for each type.
    /// No retail file holds one, so this follows the client's code and has not been checked against data.
    /// </summary>
    public class LayerModifier : IUnpackable, IPackable
    {
        public LayerModifierType Type { get; set; }
        /// <summary>
        /// The texture coordinate index. For UVTransform, the stage index.
        /// </summary>
        public uint Index { get; set; }
        /// <summary>
        /// UVTranslate and UVScale: the change in u. UVRotate: the rotation.
        /// </summary>
        public Waveform U { get; set; }
        /// <summary>
        /// UVTranslate and UVScale: the change in v.
        /// </summary>
        public Waveform V { get; set; }
        /// <summary>
        /// UVTransform: the 16 values of the matrix
        /// </summary>
        public float[] Transform { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Type = (LayerModifierType)reader.ReadByte();
            Index = reader.ReadUInt32();

            switch (Type)
            {
                case LayerModifierType.UVTranslate:
                case LayerModifierType.UVScale:
                    U = new Waveform();
                    U.Unpack(reader);
                    V = new Waveform();
                    V.Unpack(reader);
                    break;
                case LayerModifierType.UVRotate:
                    U = new Waveform();
                    U.Unpack(reader);
                    break;
                case LayerModifierType.UVTransform:
                    Transform = new float[16];
                    for (int i = 0; i < Transform.Length; i++)
                        Transform[i] = reader.ReadSingle();
                    break;
                default:
                    throw new NotImplementedException();
            }
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write((byte)Type);
            writer.Write(Index);

            switch (Type)
            {
                case LayerModifierType.UVTranslate:
                case LayerModifierType.UVScale:
                    U.Pack(writer);
                    V.Pack(writer);
                    break;
                case LayerModifierType.UVRotate:
                    U.Pack(writer);
                    break;
                case LayerModifierType.UVTransform:
                    if (Transform.Length != 16)
                        throw new InvalidOperationException("The transform holds 16 values.");
                    foreach (var value in Transform)
                        writer.Write(value);
                    break;
                default:
                    throw new NotImplementedException();
            }
        }
    }
}
