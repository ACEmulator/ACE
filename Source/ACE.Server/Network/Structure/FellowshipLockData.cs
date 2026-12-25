namespace ACE.Server.Network.Structure
{
    public class FellowshipLockData
    {
        public uint Unknown_1;
        public uint Unknown_2;
        public uint Unknown_3;
        public uint Timestamp;
        public uint Sequence;

        public FellowshipLockData() { }

        public FellowshipLockData(double timestamp)
        {
            Unknown_1 = 0x0; // always 0 in pcaps
            Unknown_2 = 0x0; // unknown?
            Unknown_3 = 0x0; // unknown?
            Timestamp = (uint)timestamp;
            Sequence = 1;
        }

        public void UpdateTimestamp(double timestamp)
        {
            Timestamp = (uint)timestamp;
            Sequence++;
        }
    }

    public static class FellowshipLockDataExtensions
    {
        public static ushort NumBuckets = 32;
    }
}
