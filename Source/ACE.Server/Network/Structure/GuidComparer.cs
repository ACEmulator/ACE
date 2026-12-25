using System.Collections.Generic;

using ACE.Entity;

namespace ACE.Server.Network.Structure
{
    public class GuidComparer : IComparer<ObjectGuid>
    {
        public ushort NumBuckets;

        public GuidComparer(ushort numBuckets)
        {
            NumBuckets = numBuckets;
        }

        public int Compare(ObjectGuid a, ObjectGuid b)
        {
            var keyA = a.Full % NumBuckets;
            var keyB = b.Full % NumBuckets;

            var result = keyA.CompareTo(keyB);

            if (result == 0)
                result = a.Full.CompareTo(b.Full);

            return result;
        }
    }
}
