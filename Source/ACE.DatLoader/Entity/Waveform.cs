using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// A value that changes over time, used by the material types.
    /// </summary>
    public class Waveform : IUnpackable, IPackable
    {
        /// <summary>
        /// WaveformType in the client: 1 none, 2 speed, 3 noise, 4 sine, 5 square, 6 bounce, 7 perlin, 8 fractal, 9 frame loop
        /// </summary>
        public uint Type { get; set; }
        public float Base { get; set; }
        public float BaseVel { get; set; }
        public float Amplitude { get; set; }
        public float AmplitudeVel { get; set; }
        public float Phase { get; set; }
        public float PhaseVel { get; set; }
        public float Frequency { get; set; }
        public float FrequencyVel { get; set; }
        public float Roughness { get; set; }
        public float RoughnessVel { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Type            = reader.ReadUInt32();
            Base            = reader.ReadSingle();
            BaseVel         = reader.ReadSingle();
            Amplitude       = reader.ReadSingle();
            AmplitudeVel    = reader.ReadSingle();
            Phase           = reader.ReadSingle();
            PhaseVel        = reader.ReadSingle();
            Frequency       = reader.ReadSingle();
            FrequencyVel    = reader.ReadSingle();
            Roughness       = reader.ReadSingle();
            RoughnessVel    = reader.ReadSingle();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Type);
            writer.Write(Base);
            writer.Write(BaseVel);
            writer.Write(Amplitude);
            writer.Write(AmplitudeVel);
            writer.Write(Phase);
            writer.Write(PhaseVel);
            writer.Write(Frequency);
            writer.Write(FrequencyVel);
            writer.Write(Roughness);
            writer.Write(RoughnessVel);
        }
    }
}
