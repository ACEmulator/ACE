using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;
using ACE.Entity.Enum;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x03. 
    /// Special thanks to Dan Skorupski for his work on Bael'Zharon's Respite, which helped fill in some of the gaps https://github.com/boardwalk/bzr
    /// </summary>
    [DatFileType(DatFileType.Animation)]
    public class Animation : FileType
    {
        public AnimationFlags Flags { get; set; }
        public uint NumParts { get; set; }
        public uint NumFrames { get; set; }
        public List<Frame> PosFrames { get; set; } = new List<Frame>();
        public List<AnimationFrame> PartFrames { get; set; } = new List<AnimationFrame>();

        public override void Unpack(BinaryReader reader)
        {
            Id          = reader.ReadUInt32();
            Flags       = (AnimationFlags)reader.ReadUInt32();
            NumParts    = reader.ReadUInt32();
            NumFrames   = reader.ReadUInt32();

            if ((Flags & AnimationFlags.PosFrames) != 0)
                PosFrames.Unpack(reader, NumFrames);

            for (uint i = 0; i < NumFrames; i++)
            {
                var animationFrame = new AnimationFrame();
                animationFrame.Unpack(reader, NumParts);
                PartFrames.Add(animationFrame);
            }
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write((uint)Flags);
            writer.Write(NumParts);
            writer.Write((uint)PartFrames.Count);

            if ((Flags & AnimationFlags.PosFrames) != 0)
                PosFrames.PackItems(writer);

            PartFrames.PackItems(writer);
        }
    }
}
