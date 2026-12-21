using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class SexCG : IUnpackable, IPackable
    {
        public string Name { get; set; }
        public uint Scale { get; set; }
        public uint SetupID { get; set; }
        public uint SoundTable { get; set; }
        public uint IconImage { get; set; }
        public uint BasePalette { get; set; }
        public uint SkinPalSet { get; set; }
        public uint PhysicsTable { get; set; }
        public uint MotionTable { get; set; }
        public uint CombatTable { get; set; }
        public ObjDesc BaseObjDesc { get; set; } = new ObjDesc();
        public List<uint> HairColorList { get; set; } = new List<uint>();
        public List<HairStyleCG> HairStyleList { get; set; } = new List<HairStyleCG>();
        public List<uint> EyeColorList { get; set; } = new List<uint>();
        public List<EyeStripCG> EyeStripList { get; set; } = new List<EyeStripCG>();
        public List<FaceStripCG> NoseStripList { get; set; } = new List<FaceStripCG>();
        public List<FaceStripCG> MouthStripList { get; set; } = new List<FaceStripCG>();
        public List<GearCG> HeadgearList { get; set; } = new List<GearCG>();
        public List<GearCG> ShirtList { get; set; } = new List<GearCG>();
        public List<GearCG> PantsList { get; set; } = new List<GearCG>();
        public List<GearCG> FootwearList { get; set; } = new List<GearCG>();
        public List<uint> ClothingColorsList { get; set; } = new List<uint>();

        // Eyes
        public uint GetEyeTexture(uint eyesStrip, bool isBald)
        {
            ObjDesc eyes;
            if (isBald)
                eyes = EyeStripList[Convert.ToInt32(eyesStrip)].ObjDescBald;
            else
                eyes = EyeStripList[Convert.ToInt32(eyesStrip)].ObjDesc;
            return eyes.TextureChanges[0].NewTexture;
        }
        public uint GetDefaultEyeTexture(uint eyesStrip, bool isBald)
        {
            ObjDesc eyes;
            if (isBald)
                eyes = EyeStripList[Convert.ToInt32(eyesStrip)].ObjDescBald;
            else
                eyes = EyeStripList[Convert.ToInt32(eyesStrip)].ObjDesc;
            return eyes.TextureChanges[0].OldTexture;
        }

        // Nose
        public uint GetNoseTexture(uint noseStrip)
        {
            ObjDesc nose = NoseStripList[Convert.ToInt32(noseStrip)].ObjDesc;
            return nose.TextureChanges[0].NewTexture;
        }
        public uint GetDefaultNoseTexture(uint noseStrip)
        {
            ObjDesc nose = NoseStripList[Convert.ToInt32(noseStrip)].ObjDesc;
            return nose.TextureChanges[0].OldTexture;
        }

        // Mouth
        public uint GetMouthTexture(uint mouthStrip)
        {
            ObjDesc mouth = MouthStripList[Convert.ToInt32(mouthStrip)].ObjDesc;
            return mouth.TextureChanges[0].NewTexture;
        }
        public uint GetDefaultMouthTexture(uint mouthStrip)
        {
            ObjDesc mouth = MouthStripList[Convert.ToInt32(mouthStrip)].ObjDesc;
            return mouth.TextureChanges[0].OldTexture;
        }

        // Hair (Head)
        public uint? GetHeadObject(uint hairStyle)
        {
            HairStyleCG hairstyle = HairStyleList[Convert.ToInt32(hairStyle)];

            // Gear Knights, both Olthoi types have multiple anim part changes.
            if (hairstyle.ObjDesc.AnimPartChanges.Count == 1)
                return hairstyle.ObjDesc.AnimPartChanges[0].PartID;
            else
                return null;
        }
        public uint? GetHairTexture(uint hairStyle)
        {
            HairStyleCG hairstyle = HairStyleList[Convert.ToInt32(hairStyle)];

            // OlthoiAcid has no TextureChanges
            if (hairstyle.ObjDesc.TextureChanges.Count > 0)
                return hairstyle.ObjDesc.TextureChanges[0].NewTexture;
            else
                return null;

        }
        public uint? GetDefaultHairTexture(uint hairStyle)
        {
            HairStyleCG hairstyle = HairStyleList[Convert.ToInt32(hairStyle)];

            // OlthoiAcid has no TextureChanges
            if (hairstyle.ObjDesc.TextureChanges.Count > 0)
                return hairstyle.ObjDesc.TextureChanges[0].OldTexture;
            else
                return null;
        }

        // Headgear
        public uint GetHeadgearWeenie(uint headgearStyle)
        {
            return HeadgearList[Convert.ToInt32(headgearStyle)].WeenieDefault;
        }
        public uint GetHeadgearClothingTable(uint headgearStyle)
        {
            return HeadgearList[Convert.ToInt32(headgearStyle)].ClothingTable;
        }

        // Shirt
        public uint GetShirtWeenie(uint shirtStyle)
        {
            return ShirtList[Convert.ToInt32(shirtStyle)].WeenieDefault;
        }
        public uint GetShirtClothingTable(uint shirtStyle)
        {
            return ShirtList[Convert.ToInt32(shirtStyle)].ClothingTable;
        }

        // Pants
        public uint GetPantsWeenie(uint pantsStyle)
        {
            return PantsList[Convert.ToInt32(pantsStyle)].WeenieDefault;
        }
        public uint GetPantsClothingTable(uint pantsStyle)
        {
            return PantsList[Convert.ToInt32(pantsStyle)].ClothingTable;
        }

        // Footwear
        public uint GetFootwearWeenie(uint footwearStyle)
        {
            return FootwearList[Convert.ToInt32(footwearStyle)].WeenieDefault;
        }
        public uint GetFootwearClothingTable(uint footwearStyle)
        {
            return FootwearList[Convert.ToInt32(footwearStyle)].ClothingTable;
        }

        public void Unpack(BinaryReader reader)
        {
            Name            = reader.ReadString();
            Scale           = reader.ReadUInt32();
            SetupID         = reader.ReadUInt32();
            SoundTable      = reader.ReadUInt32();
            IconImage       = reader.ReadUInt32();
            BasePalette     = reader.ReadUInt32();
            SkinPalSet      = reader.ReadUInt32();
            PhysicsTable    = reader.ReadUInt32();
            MotionTable     = reader.ReadUInt32();
            CombatTable     = reader.ReadUInt32();

            BaseObjDesc.Unpack(reader);

            HairColorList.UnpackSmartArray(reader);
            HairStyleList.UnpackSmartArray(reader);
            EyeColorList.UnpackSmartArray(reader);
            EyeStripList.UnpackSmartArray(reader);
            NoseStripList.UnpackSmartArray(reader);
            MouthStripList.UnpackSmartArray(reader);

            HeadgearList.UnpackSmartArray(reader);
            ShirtList.UnpackSmartArray(reader);
            PantsList.UnpackSmartArray(reader);
            FootwearList.UnpackSmartArray(reader);
            ClothingColorsList.UnpackSmartArray(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Name);
            writer.Write(Scale);
            writer.Write(SetupID);
            writer.Write(SoundTable);
            writer.Write(IconImage);
            writer.Write(BasePalette);
            writer.Write(SkinPalSet);
            writer.Write(PhysicsTable);
            writer.Write(MotionTable);
            writer.Write(CombatTable);

            BaseObjDesc.Pack(writer);

            HairColorList.PackSmartArray(writer);
            HairStyleList.PackSmartArray(writer);
            EyeColorList.PackSmartArray(writer);
            EyeStripList.PackSmartArray(writer);
            NoseStripList.PackSmartArray(writer);
            MouthStripList.PackSmartArray(writer);

            HeadgearList.PackSmartArray(writer);
            ShirtList.PackSmartArray(writer);
            PantsList.PackSmartArray(writer);
            FootwearList.PackSmartArray(writer);
            ClothingColorsList.PackSmartArray(writer);
        }
    }
}
