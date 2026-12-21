using System.Collections.Generic;
using System.IO;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity.Enum;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x01. 
    /// These are used both on their own for some pre-populated structures in the world (trees, buildings, etc) or make up SetupModel (0x02) objects.
    /// </summary>
    [DatFileType(DatFileType.GraphicsObject)]
    public class GfxObj : FileType
    {
        public GfxObjFlags Flags { get; set; }
        public List<uint> Surfaces { get; set; } = new List<uint>(); // also referred to as m_rgSurfaces in the client
        public CVertexArray VertexArray { get; set; } = new CVertexArray();

        public Dictionary<ushort, Polygon> PhysicsPolygons { get; set; } = new Dictionary<ushort, Polygon>();
        public BSPTree PhysicsBSP { get; set; } = new BSPTree();

        public Vector3 SortCenter { get; set; }

        public Dictionary<ushort, Polygon> Polygons { get; set; } = new Dictionary<ushort, Polygon>();
        public BSPTree DrawingBSP { get; set; } = new BSPTree();

        public uint DIDDegrade { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            Flags = (GfxObjFlags)reader.ReadUInt32();

            Surfaces.UnpackSmartArray(reader);

            VertexArray.Unpack(reader);

            // Has Physics 
            if ((Flags & GfxObjFlags.HasPhysics) != 0)
            {
                PhysicsPolygons.UnpackSmartArray(reader);

                PhysicsBSP.Unpack(reader, BSPType.Physics);
            }

            SortCenter = reader.ReadVector3();

            // Has Drawing 
            if ((Flags & GfxObjFlags.HasDrawing) != 0)
            {
                Polygons.UnpackSmartArray(reader);

                DrawingBSP.Unpack(reader, BSPType.Drawing);
            }

            if ((Flags & GfxObjFlags.HasDIDDegrade) != 0)
                DIDDegrade = reader.ReadUInt32();
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write((uint)Flags);

            Surfaces.PackSmartArray(writer);

            VertexArray.Pack(writer);

            if ((Flags & GfxObjFlags.HasPhysics) != 0)
            {
                PhysicsPolygons.PackSmartArray(writer);

                PhysicsBSP.Pack(writer, BSPType.Physics);
            }

            writer.WriteVector3(SortCenter);

            if ((Flags & GfxObjFlags.HasDrawing) != 0)
            {
                Polygons.PackSmartArray(writer);

                DrawingBSP.Pack(writer, BSPType.Drawing);
            }

            if ((Flags & GfxObjFlags.HasDIDDegrade) != 0)
                writer.Write(DIDDegrade);
        }
    }
}
