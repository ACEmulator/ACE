using System.Collections.Generic;
using System.IO;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity.Enum;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x02. 
    /// They are basically 3D model descriptions.
    /// </summary>
    /// <remarks>
    /// A big huge thank you to "Pea" for his trailblazing work on decoding this structure. Without his work on this, we might still be decoding models on cave walls.
    /// </remarks>
    [DatFileType(DatFileType.Setup)]
    public class SetupModel : FileType
    {
        public SetupFlags Flags { get; set; }
        public bool AllowFreeHeading { get; set; }
        public bool HasPhysicsBSP { get; set; }
        public List<uint> Parts { get; set; } = new List<uint>();
        public List<uint> ParentIndex { get; set; } = new List<uint>();
        public List<Vector3> DefaultScale { get; set; } = new List<Vector3>();
        public Dictionary<int, LocationType> HoldingLocations { get; set; } = new Dictionary<int, LocationType>();
        public Dictionary<int, LocationType> ConnectionPoints { get; set; } = new Dictionary<int, LocationType>();
        public Dictionary<int, PlacementType> PlacementFrames { get; set; } = new Dictionary<int, PlacementType>();
        public List<CylSphere> CylSpheres { get; set; } = new List<CylSphere>();
        public List<Sphere> Spheres { get; set; } = new List<Sphere>();
        public float Height { get; set; }
        public float Radius { get; set; }
        public float StepUpHeight { get; set; }
        public float StepDownHeight { get; set; }
        public Sphere SortingSphere { get; set; } = new Sphere();
        public Sphere SelectionSphere { get; set; } = new Sphere();
        public Dictionary<int, LightInfo> Lights { get; set; } = new Dictionary<int, LightInfo>();
        public uint DefaultAnimation { get; set; }
        public uint DefaultScript { get; set; }
        public uint DefaultMotionTable { get; set; }
        public uint DefaultSoundTable { get; set; }
        public uint DefaultScriptTable { get; set; }

        public bool HasMissileFlightPlacement { get; set; } = false;

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            Flags = (SetupFlags)reader.ReadUInt32();

            AllowFreeHeading    = (Flags & SetupFlags.AllowFreeHeading) != 0;
            HasPhysicsBSP       = (Flags & SetupFlags.HasPhysicsBSP) != 0;

            // Get all the GraphicsObjects in this SetupModel. These are all the 01-types.
            uint numParts = reader.ReadUInt32();
            for (int i = 0; i < numParts; i++)
                Parts.Add(reader.ReadUInt32());

            if ((Flags & SetupFlags.HasParent) != 0)
            {
                for (int i = 0; i < numParts; i++)
                    ParentIndex.Add(reader.ReadUInt32());
            }

            if ((Flags & SetupFlags.HasDefaultScale) != 0)
            {
                for (int i = 0; i < numParts; i++)
                    DefaultScale.Add(reader.ReadVector3());
            }

            HoldingLocations.Unpack(reader);
            ConnectionPoints.Unpack(reader);

            int placementsCount = reader.ReadInt32();
            for (int i = 0; i < placementsCount; i++)
            {
                int key = reader.ReadInt32();
                // there is a frame for each Part
                var placementType = new PlacementType();
                placementType.Unpack(reader, (uint)Parts.Count);
                PlacementFrames.Add(key, placementType);
                if (key == (int)Placement.MissileFlight)
                    HasMissileFlightPlacement = true;
            }

            CylSpheres.Unpack(reader);

            Spheres.Unpack(reader);

            Height          = reader.ReadSingle();
            Radius          = reader.ReadSingle();
            StepUpHeight    = reader.ReadSingle();
            StepDownHeight  = reader.ReadSingle();

            SortingSphere.Unpack(reader);
            SelectionSphere.Unpack(reader);

            Lights.Unpack(reader);

            DefaultAnimation    = reader.ReadUInt32();
            DefaultScript       = reader.ReadUInt32();
            DefaultMotionTable  = reader.ReadUInt32();
            DefaultSoundTable   = reader.ReadUInt32();
            DefaultScriptTable  = reader.ReadUInt32();
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write((uint)Flags);

            writer.Write((uint)Parts.Count);
            foreach (var part in Parts)
                writer.Write(part);

            if ((Flags & SetupFlags.HasParent) != 0)
            {
                foreach (var parent in ParentIndex)
                    writer.Write(parent);
            }

            if ((Flags & SetupFlags.HasDefaultScale) != 0)
            {
                foreach (var scale in DefaultScale)
                    writer.WriteVector3(scale);
            }

            HoldingLocations.Pack(writer);
            ConnectionPoints.Pack(writer);

            PlacementFrames.Pack(writer);

            CylSpheres.Pack(writer);

            Spheres.Pack(writer);

            writer.Write(Height);
            writer.Write(Radius);
            writer.Write(StepUpHeight);
            writer.Write(StepDownHeight);

            SortingSphere.Pack(writer);
            SelectionSphere.Pack(writer);

            Lights.Pack(writer);

            writer.Write(DefaultAnimation);
            writer.Write(DefaultScript);
            writer.Write(DefaultMotionTable);
            writer.Write(DefaultSoundTable);
            writer.Write(DefaultScriptTable);
        }

        public static SetupModel CreateSimpleSetup()
        {
            var setup = new SetupModel();

            setup.SortingSphere = Sphere.CreateDummySphere();
            setup.SelectionSphere = Sphere.CreateDummySphere();
            setup.AllowFreeHeading = true;

            return setup;
        }
    }
}
