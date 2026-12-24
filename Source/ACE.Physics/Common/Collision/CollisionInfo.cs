using System.Collections.Generic;
using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What a transition has run into so far: the plane it stands on, the normals to slide along and the objects it touched.
    /// </summary>
    public sealed class CollisionInfo
    {
        public bool LastKnownContactPlaneValid;
        public Plane LastKnownContactPlane;
        public bool LastKnownContactPlaneIsWater;
        public bool ContactPlaneValid;
        public Plane ContactPlane;
        public uint ContactPlaneCellId;
        public uint LastKnownContactPlaneCellId;
        public bool ContactPlaneIsWater;
        public bool SlidingNormalValid;
        public Vector3 SlidingNormal;
        public bool CollisionNormalValid;
        public Vector3 CollisionNormal;
        public readonly List<PhysicsObj> CollideObject = new List<PhysicsObj>();
        public PhysicsObj LastCollidedObject;
        public bool CollidedWithEnvironment;
        public int FramesStationaryFall;

        /// <summary>
        /// The moving object may enter the restricted cells of this transition: it was asked once and need not be asked for each cell.
        /// </summary>
        public bool VerifiedRestrictions;

        public void SetContactPlane(Plane plane, bool isWater)
        {
            ContactPlaneValid = true;
            ContactPlane = plane;
            ContactPlaneIsWater = isWater;
        }

        /// <summary>
        /// The normal is kept as given, at any length. Only one too short to have a direction becomes zero.
        /// </summary>
        public void SetCollisionNormal(Vector3 normal)
        {
            CollisionNormalValid = true;
            CollisionNormal = normal;

            if (VectorExtensions.NormalizeCheckSmall(ref normal))
                CollisionNormal = Vector3.Zero;
        }

        /// <summary>
        /// Keeps the level part of the normal, at any length.
        /// </summary>
        public void SetSlidingNormal(Vector3 normal)
        {
            SlidingNormalValid = true;
            SlidingNormal = new Vector3(normal.X, normal.Y, 0.0f);

            if (VectorExtensions.NormalizeCheckSmall(ref normal))
                SlidingNormal = Vector3.Zero;
        }

        public void AddObject(PhysicsObj obj, TransitionState state)
        {
            if (CollideObject.Contains(obj))
                return;

            CollideObject.Add(obj);

            if (state != TransitionState.OK)
                LastCollidedObject = obj;
        }

        /// <summary>
        /// A placement that did not fit and may slide starts over without the objects it touched. Everything else is kept.
        /// </summary>
        public void ForgetCollidedObjects()
        {
            CollideObject.Clear();
        }

        public void Reset()
        {
            LastKnownContactPlaneValid = false;
            LastKnownContactPlane = default;
            LastKnownContactPlaneIsWater = false;
            ContactPlaneValid = false;
            ContactPlane = default;
            ContactPlaneCellId = 0;
            LastKnownContactPlaneCellId = 0;
            ContactPlaneIsWater = false;
            SlidingNormalValid = false;
            SlidingNormal = default;
            CollisionNormalValid = false;
            CollisionNormal = default;
            CollideObject.Clear();
            LastCollidedObject = null;
            CollidedWithEnvironment = false;
            FramesStationaryFall = 0;
            VerifiedRestrictions = false;
        }
    }
}
