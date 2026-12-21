using System.Collections.Generic;
using System.Numerics;

namespace ACE.Physics.Common
{
    /// <summary>
    /// A BSP tree of an object's or a cell's geometry. See <see cref="BspNode"/> for the two kinds.
    /// </summary>
    public sealed class BspTree
    {
        public readonly BspNode RootNode;

        public BspTree(DatLoader.Entity.BSPTree bsp, Dictionary<ushort, Polygon> polygons)
        {
            RootNode = new BspNode(bsp.RootNode, polygons);
        }

        /// <summary>
        /// The sphere around everything in a physics tree.
        /// </summary>
        public Sphere GetSphere()
        {
            return RootNode.Sphere;
        }

        /// <summary>
        /// Looks for the place along a movement where a sphere just touches the polygon it hit.
        /// </summary>
        /// <param name="checkPos">The sphere at the end of the movement. It is moved while looking, whatever the answer.</param>
        /// <param name="curPos">Where the sphere's centre was at the start of the movement.</param>
        public bool AdjustToPlane(ref Sphere checkPos, Vector3 curPos, Polygon hitPoly, Vector3 contactPoint)
        {
            var movement = checkPos.Center - curPos;

            var lowerTime = 0.0;
            var upperTime = 1.0;

            const int maxIterations = 15;

            var tries = 0;

            for (;;)
            {
                var touchTime = hitPoly.AdjustSphereToPoly(checkPos, curPos, movement);

                // the movement starts at the polygon's plane: there is no place before it to take the sphere back to
                if (touchTime == 1.0f)
                    break;

                checkPos.Center = curPos + movement * (float)touchTime;

                // the polygon that is hit there is the one of the next try
                if (!RootNode.SphereIntersectsPoly(checkPos, movement, ref hitPoly, ref contactPoint))
                {
                    lowerTime = touchTime;
                    break;
                }

                upperTime = touchTime;

                if (++tries >= maxIterations)
                    return false;
            }

            // the halving goes on with the tries the first loop left
            for (; tries < maxIterations; tries++)
            {
                var averageTime = (lowerTime + upperTime) * 0.5f;

                checkPos.Center = curPos + movement * (float)averageTime;

                if (RootNode.SphereIntersectsPoly(checkPos, movement, ref hitPoly, ref contactPoint))
                    upperTime = averageTime;
                else
                    lowerTime = averageTime;

                if (upperTime - lowerTime < 0.02)
                    break;
            }

            checkPos.Center = curPos + movement * (float)lowerTime;

            return true;
        }

        public bool BoxIntersectsCellBsp(in BBox box)
        {
            return RootNode.BoxIntersectsCellBsp(box);
        }

        public bool PointInsideCellBsp(Vector3 origin)
        {
            return RootNode.PointInsideCellBsp(origin);
        }

        public BoundingType SphereIntersectsCellBsp(in Sphere sphere)
        {
            return RootNode.SphereIntersectsCellBsp(sphere.Center, sphere.Radius);
        }

        public BoundingType SphereIntersectsCellBsp(Vector3 center, float radius)
        {
            return RootNode.SphereIntersectsCellBsp(center, radius);
        }

        // What follows checks the spheres of a transition against the tree. The path holds the spheres in the tree's space
        // (SpherePath.CacheLocalSpaceSphere), and scale is the scale of the object the tree belongs to.

        public TransitionState FindCollisions(Transition transition, float scale)
        {
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            var center = path.LocalSpaceCurrCenter[0].Center;

            ref var localSphere = ref path.LocalSpaceSphere[0];

            // the second sphere, read only when the path has two
            ref var localSphere1 = ref path.LocalSpaceSphere[1];

            var movement = localSphere.Center - center;

            if (path.InsertType == InsertType.Placement || path.ObstructionEthereal)
            {
                var clearCell = true;

                if (path.BuildingCheck)
                    clearCell = !path.HitsInteriorCell;

                if (RootNode.SphereIntersectsSolid(localSphere, clearCell) || path.NumSphere > 1 && RootNode.SphereIntersectsSolid(localSphere1, clearCell))
                    return TransitionState.Collided;

                return TransitionState.OK;
            }

            if (path.CheckWalkable)
                return CheckWalkable(path, localSphere);

            if (path.StepDown)
                return StepSphereDown(transition, localSphere, scale);

            Polygon hitPoly = null;

            if (path.Collide)
            {
                var changed = false;
                var validPos = localSphere;

                RootNode.FindWalkable(ref path.WalkInterp, path.WalkableAllowance, ref validPos, ref hitPoly, movement, path.LocalSpaceZ, ref changed);

                if (changed)
                {
                    var offset = validPos.Center - localSphere.Center;
                    var globalOffset = path.LocalSpacePos.LocalToGlobalVec(offset) * scale;
                    path.AddOffsetToCheckPos(globalOffset);

                    var contactPlane = PlaneExtensions.LocalToGlobal(path.CheckPos, path.LocalSpacePos, hitPoly.Plane);
                    contactPlane.D *= scale;

                    collisions.SetContactPlane(contactPlane, false);
                    collisions.ContactPlaneCellId = path.CheckPos.Cell;
                    path.SetWalkable(validPos, hitPoly, path.LocalSpaceZ, path.LocalSpacePos, scale);

                    return TransitionState.Adjusted;
                }

                return TransitionState.OK;
            }

            var contactPoint = Vector3.Zero;

            var obj = transition.ObjectInfo;

            if ((obj.State & ObjectInfoState.Contact) != 0)
            {
                if (RootNode.SphereIntersectsPoly(localSphere, movement, ref hitPoly, ref contactPoint))
                    return StepSphereUp(transition, hitPoly.Plane.Normal);

                if (path.NumSphere > 1)
                {
                    Polygon hitPoly1 = null;

                    if (RootNode.SphereIntersectsPoly(localSphere1, movement, ref hitPoly1, ref contactPoint))
                        return SlideSphere(transition, hitPoly1.Plane.Normal);

                    if (hitPoly1 != null)
                        return NegPolyHit(path, hitPoly1, false);

                    if (hitPoly != null)
                        return NegPolyHit(path, hitPoly, true);
                }

                return TransitionState.OK;
            }

            if (RootNode.SphereIntersectsPoly(localSphere, movement, ref hitPoly, ref contactPoint) || hitPoly != null)
            {
                if ((obj.State & ObjectInfoState.PathClipped) != 0)
                    return CollideWithPt(transition, localSphere, center, hitPoly, contactPoint, scale);

                var collisionNormal = path.LocalSpacePos.LocalToGlobalVec(hitPoly.Plane.Normal);

                path.WalkableAllowance = PhysicsGlobals.LandingZ;
                path.SetCollide(collisionNormal);

                return TransitionState.Adjusted;
            }
            else if (path.NumSphere > 1)
            {
                if (RootNode.SphereIntersectsPoly(localSphere1, movement, ref hitPoly, ref contactPoint) || hitPoly != null)
                {
                    var collisionNormal = path.LocalSpacePos.LocalToGlobalVec(hitPoly.Plane.Normal);
                    collisions.SetCollisionNormal(collisionNormal);

                    return TransitionState.Collided;
                }
            }

            return TransitionState.OK;
        }

        private TransitionState CheckWalkable(SpherePath path, in Sphere checkPos)
        {
            return RootNode.HitsWalkable(path.WalkableAllowance, checkPos, path.LocalSpaceZ) ? TransitionState.Collided : TransitionState.OK;
        }

        private TransitionState CollideWithPt(Transition transition, in Sphere checkPos, Vector3 curPos, Polygon hitPoly, Vector3 contactPoint, float scale)
        {
            var obj = transition.ObjectInfo;
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            var collisionNormal = path.LocalSpacePos.LocalToGlobalVec(hitPoly.Plane.Normal);

            if ((obj.State & ObjectInfoState.PerfectClip) == 0)
            {
                collisions.SetCollisionNormal(collisionNormal);
                return TransitionState.Collided;
            }

            var validPos = checkPos;

            if (!AdjustToPlane(ref validPos, curPos, hitPoly, contactPoint))
                return TransitionState.Collided;

            collisions.SetCollisionNormal(collisionNormal);

            var adjusted = validPos.Center - checkPos.Center;
            var offset = path.LocalSpacePos.LocalToGlobalVec(adjusted) * scale;
            path.AddOffsetToCheckPos(offset);

            return TransitionState.Adjusted;
        }

        private static TransitionState NegPolyHit(SpherePath path, Polygon hitPoly, bool stepUp)
        {
            var collisionNormal = path.LocalSpacePos.LocalToGlobalVec(hitPoly.Plane.Normal);
            path.SetNegPolyHit(stepUp, collisionNormal);

            return TransitionState.OK;
        }

        /// <summary>
        /// Pushes the spheres of a placement out of the tree's solid parts, in up to twenty tries over a growing distance.
        /// </summary>
        public TransitionState PlacementInsert(Transition transition)
        {
            const int maxIterations = 20;

            var path = transition.SpherePath;

            var validPos = path.LocalSpaceSphere[0];
            var rad = validPos.Radius;

            var hasSecond = path.NumSphere > 1;
            var validPos1 = hasSecond ? path.LocalSpaceSphere[1] : default;

            var clearCell = true;

            if (path.BuildingCheck)
                clearCell = !path.HitsInteriorCell;

            Polygon hitPoly = null;

            for (var i = 0; i < maxIterations; i++)
            {
                var centerSolid = false;

                if (RootNode.SphereIntersectsSolidPoly(validPos, rad, ref centerSolid, ref hitPoly, clearCell))
                {
                    if (hitPoly != null)
                    {
                        hitPoly.AdjustToPlacementPoly(ref validPos, ref validPos1, hasSecond, rad, centerSolid, clearCell);
                        continue;
                    }
                }
                else
                {
                    if (path.NumSphere >= 2)
                    {
                        if (RootNode.SphereIntersectsSolidPoly(validPos1, rad, ref centerSolid, ref hitPoly, clearCell))
                        {
                            if (hitPoly != null)
                            {
                                hitPoly.AdjustToPlacementPoly(ref validPos1, ref validPos, true, rad, centerSolid, clearCell);
                                continue;
                            }
                        }
                        else
                            return PlacementInsertInner(validPos, path, i);
                    }
                    else
                        return PlacementInsertInner(validPos, path, i);
                }

                rad *= 2;
            }

            return TransitionState.Collided;
        }

        private static TransitionState PlacementInsertInner(in Sphere validPos, SpherePath path, int iteration)
        {
            if (iteration == 0)
                return TransitionState.OK;

            var adjust = validPos.Center - path.LocalSpaceSphere[0].Center;
            var offset = path.LocalSpacePos.LocalToGlobalVec(adjust);
            path.AddOffsetToCheckPos(offset);

            return TransitionState.Adjusted;
        }

        private static TransitionState SlideSphere(Transition transition, Vector3 collisionNormal)
        {
            var path = transition.SpherePath;

            var globNormal = path.LocalSpacePos.LocalToGlobalVec(collisionNormal);

            return Sphere.SlideSphere(path.GlobalSphere[0], transition, ref globNormal, path.GlobalCurrCenter[0].Center);
        }

        private TransitionState StepSphereDown(Transition transition, in Sphere checkPos, float scale)
        {
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            var stepDownAmount = -(path.StepDownAmt * path.WalkInterp);

            var movement = path.LocalSpaceZ * stepDownAmount * (1.0f / scale);

            var validPos = checkPos;
            var changed = false;
            Polygon polyHit = null;

            RootNode.FindWalkable(ref path.WalkInterp, path.WalkableAllowance, ref validPos, ref polyHit, movement, path.LocalSpaceZ, ref changed);

            if (changed)
            {
                var adjusted = validPos.Center - checkPos.Center;
                var offset = path.LocalSpacePos.LocalToGlobalVec(adjusted) * scale;

                // the cells are not looked for again after this move
                path.CheckPos.Frame.Origin += offset;
                path.CacheGlobalSphere(offset);

                var contactPlane = PlaneExtensions.LocalToGlobal(path.CheckPos, path.LocalSpacePos, polyHit.Plane);

                collisions.ContactPlaneValid = true;
                collisions.ContactPlane.Normal = contactPlane.Normal;
                collisions.ContactPlane.D = contactPlane.D * scale;
                collisions.ContactPlaneIsWater = false;
                collisions.ContactPlaneCellId = path.CheckPos.Cell;

                path.SetWalkable(validPos, polyHit, path.LocalSpaceZ, path.LocalSpacePos, scale);

                return TransitionState.Adjusted;
            }

            return TransitionState.OK;
        }

        private static TransitionState StepSphereUp(Transition transition, Vector3 collisionNormal)
        {
            var path = transition.SpherePath;

            var globNormal = path.LocalSpacePos.LocalToGlobalVec(collisionNormal);

            if (transition.StepUp(globNormal))
                return TransitionState.OK;

            return path.StepUpSlide(transition);
        }
    }
}
