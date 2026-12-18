using System.IO;

namespace ACE.DatLoader.Entity
{
    public class AnimData : IUnpackable, IPackable
    {
        public uint AnimId { get; set; }
        public int LowFrame { get; set; }
        public int HighFrame { get; set; }
        /// <summary>
        /// Negative framerates play animation in reverse
        /// </summary>
        public float Framerate { get; set; }

        public void Unpack(BinaryReader reader)
        {
            AnimId      = reader.ReadUInt32();
            LowFrame    = reader.ReadInt32();
            HighFrame   = reader.ReadInt32();
            Framerate   = reader.ReadSingle();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(AnimId);
            writer.Write(LowFrame);
            writer.Write(HighFrame);
            writer.Write(Framerate);
        }

        public override string ToString()
        {
            return $"AnimId: {AnimId:X8}, LowFrame: {LowFrame}, HighFrame: {HighFrame}, FrameRate: {Framerate}";
        }
    }
}
