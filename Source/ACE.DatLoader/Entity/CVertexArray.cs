using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// A list of indexed vertices, and their associated type
    /// </summary>
    public class CVertexArray : IUnpackable, IPackable
    {
        public int VertexType { get; set; }
        public Dictionary<ushort, SWVertex> Vertices { get; set; } = new Dictionary<ushort, SWVertex>();

        public void Unpack(BinaryReader reader)
        {
            VertexType = reader.ReadInt32();

            var numVertices = reader.ReadUInt32();

            if (VertexType == 1)
                Vertices.Unpack(reader, numVertices);
            else
                throw new NotImplementedException();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(VertexType);

            writer.Write((uint)Vertices.Count);

            if (VertexType == 1)
                Vertices.PackItems(writer);
            else
                throw new NotImplementedException();
        }
    }
}
