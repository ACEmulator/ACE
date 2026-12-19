using System;
using System.Numerics;

using ACE.DatLoader.Entity;
using ACE.Entity;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Where the scenery of a land cell stands: place, turn and size of each object, worked out from the cell's coordinate alone.
    /// </summary>
    public static class ScenePlacement
    {
        /// <param name="ix">The land coordinate of the cell.</param>
        /// <param name="iq">The number of the object in its scene.</param>
        public static Vector3 Displace(ObjectDesc obj, uint ix, uint iy, uint iq)
        {
            float x;
            float y;
            float z;

            var loc = obj.BaseLoc.Origin;

            if (obj.DisplaceX <= 0)
                x = loc.X;
            else
                x = (float)((1813693831 * iy - (iq + 45773) * (1360117743 * iy * ix + 1888038839) - 1109124029 * ix)
                    * 2.3283064e-10 * obj.DisplaceX + loc.X);

            if (obj.DisplaceY <= 0)
                y = loc.Y;
            else
                y = (float)((1813693831 * iy - (iq + 72719) * (1360117743 * iy * ix + 1888038839) - 1109124029 * ix)
                    * 2.3283064e-10 * obj.DisplaceY + loc.Y);

            z = loc.Z;

            var quadrant = (1813693831 * iy - ix * (1870387557 * iy + 1109124029) - 402451965) * 2.3283064e-10;

            if (quadrant >= 0.75) return new Vector3(y, -x, z);
            if (quadrant >= 0.5) return new Vector3(-x, -y, z);
            if (quadrant >= 0.25) return new Vector3(-y, x, z);

            return new Vector3(x, y, z);
        }

        public static float ScaleObj(ObjectDesc obj, uint x, uint y, uint k)
        {
            var minScale = obj.MinScale;
            var maxScale = obj.MaxScale;

            if (minScale == maxScale)
                return maxScale;

            return (float)(Math.Pow(maxScale / minScale,
                (1813693831 * y - (k + 32593) * (1360117743 * y * x + 1888038839) - 1109124029 * x) * 2.3283064e-10) * minScale);
        }

        public static WorldFrame RotateObj(ObjectDesc obj, uint x, uint y, uint k, Vector3 loc)
        {
            var frame = obj.BaseLoc.ToWorldFrame();
            frame.Origin = loc;

            if (obj.MaxRotation > 0.0f)
            {
                var degrees = (float)((1813693831 * y - (k + 63127) * (1360117743 * y * x + 1888038839) - 1109124029 * x) * 2.3283064e-10 * obj.MaxRotation);
                frame.SetHeading(degrees);
            }

            return frame;
        }

        /// <summary>
        /// Turns the object to face down the slope it stands on.
        /// </summary>
        public static WorldFrame ObjAlign(ObjectDesc obj, Plane plane, Vector3 loc)
        {
            var frame = obj.BaseLoc.ToWorldFrame();
            frame.Origin = loc;

            var negNormal = -plane.Normal;
            var degrees = negNormal.GetHeading();
            frame.SetHeading(degrees);

            return frame;
        }

        public static bool CheckSlope(ObjectDesc obj, float z)
        {
            return z >= obj.MinSlope && z <= obj.MaxSlope;
        }
    }
}
