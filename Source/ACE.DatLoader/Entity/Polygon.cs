using System.Collections.Generic;
using System.IO;
using ACE.Entity.Enum;

namespace ACE.DatLoader.Entity
{
    public class Polygon : IUnpackable, IPackable
    {
        public byte NumPts { get; set; }
        public StipplingType Stippling { get; set; } // Whether it has that textured/bumpiness to it

        public CullMode SidesType { get; set; }
        public short PosSurface { get; set; }
        public short NegSurface { get; set; }

        public List<short> VertexIds { get; set; } = new List<short>();

        public List<byte> PosUVIndices { get; set; } = new List<byte>();
        public List<byte> NegUVIndices { get; set; } = new List<byte>();

        public List<SWVertex> Vertices { get; set; }

        public void Unpack(BinaryReader reader)
        {
            NumPts      = reader.ReadByte();
            Stippling   = (StipplingType)reader.ReadByte();

            SidesType   = (CullMode)reader.ReadInt32();
            PosSurface  = reader.ReadInt16();
            NegSurface  = reader.ReadInt16();

            for (short i = 0; i < NumPts; i++)
                VertexIds.Add(reader.ReadInt16());

            if (!Stippling.HasFlag(StipplingType.NoPos))
            {
                for (short i = 0; i < NumPts; i++)
                    PosUVIndices.Add(reader.ReadByte());
            }

            if (SidesType == CullMode.Clockwise && !Stippling.HasFlag(StipplingType.NoNeg))
            {
                for (short i = 0; i < NumPts; i++)
                    NegUVIndices.Add(reader.ReadByte());
            }

            if (SidesType == CullMode.None)
            {
                NegSurface = PosSurface;
                NegUVIndices = PosUVIndices;
            }
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write((byte)VertexIds.Count);
            writer.Write((byte)Stippling);

            writer.Write((int)SidesType);
            writer.Write(PosSurface);
            writer.Write(NegSurface);

            foreach (var vertexId in VertexIds)
                writer.Write(vertexId);

            if (!Stippling.HasFlag(StipplingType.NoPos))
            {
                foreach (var index in PosUVIndices)
                    writer.Write(index);
            }

            if (SidesType == CullMode.Clockwise && !Stippling.HasFlag(StipplingType.NoNeg))
            {
                foreach (var index in NegUVIndices)
                    writer.Write(index);
            }
        }

        public void LoadVertices(CVertexArray vertexArray)
        {
            Vertices = new List<SWVertex>();

            foreach (var id in VertexIds)
                Vertices.Add(vertexArray.Vertices[(ushort)id]);
        }
    }
}
