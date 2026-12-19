using System.Collections.Generic;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The objects attached to an object, such as what a creature holds, and where each sits.
    /// </summary>
    public sealed class ChildList
    {
        public readonly List<PhysicsObj> Objects = new List<PhysicsObj>();

        /// <summary>
        /// Where each child sits against the part it is attached to.
        /// </summary>
        public readonly List<WorldFrame> Frames = new List<WorldFrame>();

        /// <summary>
        /// The part each child is attached to, or -1 for the object itself.
        /// </summary>
        public readonly List<int> PartNumbers = new List<int>();

        public readonly List<int> LocationIds = new List<int>();

        public int NumObjects => Objects.Count;

        public int FindChildIndex(PhysicsObj obj)
        {
            for (var i = 0; i < Objects.Count; i++)
            {
                if (Objects[i].Id == obj.Id)
                    return i;
            }

            return -1;
        }

        public void AddChild(PhysicsObj obj, in WorldFrame frame, int partIdx, int locationId)
        {
            Objects.Add(obj);
            Frames.Add(frame);
            PartNumbers.Add(partIdx);
            LocationIds.Add(locationId);
        }

        public bool RemoveChild(PhysicsObj obj)
        {
            var idx = FindChildIndex(obj);

            if (idx == -1)
                return false;

            Objects.RemoveAt(idx);
            Frames.RemoveAt(idx);
            PartNumbers.RemoveAt(idx);
            LocationIds.RemoveAt(idx);

            return true;
        }
    }
}
