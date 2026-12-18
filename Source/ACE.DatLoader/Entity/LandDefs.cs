using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class LandDefs : IUnpackable, IPackable
    {
        public int NumBlockLength { get; set; }
        public int NumBlockWidth { get; set; }
        public float SquareLength { get; set; }
        public int LBlockLength { get; set; }
        public int VertexPerCell { get; set; }
        public float MaxObjHeight { get; set; }
        public float SkyHeight { get; set; }
        public float RoadWidth { get; set; }

        public List<float> LandHeightTable { get; set; } = new List<float>();

        public void Unpack(BinaryReader reader)
        {
            NumBlockLength  = reader.ReadInt32();
            NumBlockWidth   = reader.ReadInt32();
            SquareLength    = reader.ReadSingle();
            LBlockLength    = reader.ReadInt32();
            VertexPerCell   = reader.ReadInt32();
            MaxObjHeight    = reader.ReadSingle();
            SkyHeight       = reader.ReadSingle();
            RoadWidth       = reader.ReadSingle();

            for (int i = 0; i < 256; i++)
                LandHeightTable.Add(reader.ReadSingle());
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(NumBlockLength);
            writer.Write(NumBlockWidth);
            writer.Write(SquareLength);
            writer.Write(LBlockLength);
            writer.Write(VertexPerCell);
            writer.Write(MaxObjHeight);
            writer.Write(SkyHeight);
            writer.Write(RoadWidth);

            if (LandHeightTable.Count != 256)
                throw new InvalidOperationException("The land height table holds 256 heights.");

            foreach (var height in LandHeightTable)
                writer.Write(height);
        }
    }
}
