using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// One part of an object: a model, its size and where it is.
    /// </summary>
    public sealed class PhysicsPart
    {
        public GfxObj GfxObj;
        public Vector3 GfxObjScale = Vector3.One;
        public PhysicsObj PhysicsObj;
        public int PhysObjIndex = -1;

        private WorldPosition pos = new WorldPosition(0, WorldFrame.Identity);
        private bool usesOwnerPosition;

        public PhysicsPart()
        {
        }

        public PhysicsPart(GfxObj gfxObj)
        {
            GfxObj = gfxObj;
        }

        /// <summary>
        /// Where the part is. A part that stands exactly where its object stands has no place of its own: it uses the object's.
        /// </summary>
        public ref WorldPosition Pos
        {
            get
            {
                if (usesOwnerPosition)
                    return ref PhysicsObj.Position;

                return ref pos;
            }
        }

        /// <summary>
        /// From now on the part is where its object is, whatever happens to the object's position.
        /// </summary>
        public void UseOwnerPosition()
        {
            usesOwnerPosition = true;
        }

        public TransitionState FindObjCollisions(Transition transition)
        {
            if (GfxObj == null || GfxObj.PhysicsBsp == null)
                return TransitionState.OK;

            var path = transition.SpherePath;

            path.CacheLocalSpaceSphere(Pos, GfxObjScale.Z);

            var physicsSphere = GfxObj.PhysicsSphere.Value;

            for (var i = 0; i < path.NumSphere; i++)
            {
                ref var localSpaceSphere = ref path.LocalSpaceSphere[i];

                var offset = physicsSphere.Center - localSpaceSphere.Center;
                var radsum = physicsSphere.Radius + localSpaceSphere.Radius;

                if (offset.LengthSquared() - radsum * radsum < PhysicsGlobals.Epsilon)
                {
                    if (path.InsertType == InsertType.InitialPlacement)
                        return GfxObj.PhysicsBsp.PlacementInsert(transition);

                    return GfxObj.PhysicsBsp.FindCollisions(transition, GfxObjScale.Z);
                }
            }

            return TransitionState.OK;
        }

        public BBox GetBoundingBox()
        {
            return GfxObj.GfxBoundBox;
        }
    }
}
