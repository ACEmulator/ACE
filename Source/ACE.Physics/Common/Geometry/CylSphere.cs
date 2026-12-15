using System;
using System.Numerics;

using ACE.Entity;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    /// <summary>
    /// An upright cylinder, as a creature's body is for a collision: a low point, a height and a radius.
    /// </summary>
    public struct CylSphere : IEquatable<CylSphere>
    {
        public Vector3 LowPoint;
        public float Height;
        public float Radius;

        public CylSphere(Vector3 lowPoint, float height, float radius)
        {
            LowPoint = lowPoint;
            Height = height;
            Radius = radius;
        }

        public CylSphere(DatLoader.Entity.CylSphere cylSphere)
        {
            LowPoint = cylSphere.Origin;
            Height = cylSphere.Height;
            Radius = cylSphere.Radius;
        }

        // What follows checks the spheres of a transition against this cylinder, as a part of some object. The cylinder is
        // in the space of the landblock of the place being checked, except where a position for it is given.

        /// <summary>
        /// The cylinder is in the space of an object at pos, of an object scaled by scale.
        /// </summary>
        public readonly TransitionState IntersectsSphere(in WorldPosition pos, float scale, Transition transition)
        {
            var path = transition.SpherePath;

            path.LocalSpacePos = pos;

            var global = new CylSphere(path.CheckPos.LocalToGlobal(pos, LowPoint * scale), Height * scale, Radius * scale);

            return global.IntersectsSphere(transition);
        }

        public readonly TransitionState IntersectsSphere(Transition transition)
        {
            var obj = transition.ObjectInfo;
            var path = transition.SpherePath;

            ref var globSphere = ref path.GlobalSphere[0];
            var disp = globSphere.Center - LowPoint;

            // the second sphere, read only when the path has two
            ref var globSphere1 = ref path.GlobalSphere[1];
            var disp1 = Vector3.Zero;

            if (path.NumSphere > 1)
                disp1 = globSphere1.Center - LowPoint;

            var radsum = Radius - PhysicsGlobals.Epsilon + globSphere.Radius;

            if (path.InsertType == InsertType.Placement || path.ObstructionEthereal)
            {
                if (CollidesWithSphere(globSphere, disp, radsum))
                    return TransitionState.Collided;

                if (path.NumSphere > 1 && CollidesWithSphere(globSphere1, disp1, radsum))
                    return TransitionState.Collided;

                return TransitionState.OK;
            }

            if (path.StepDown)
                return StepSphereDown(transition, globSphere, disp, radsum);

            if (path.CheckWalkable)
            {
                if (CollidesWithSphere(globSphere, disp, radsum))
                    return TransitionState.Collided;

                if (path.NumSphere > 1)
                {
                    if (CollidesWithSphere(globSphere1, disp1, radsum))
                        return TransitionState.Collided;
                }

                return TransitionState.OK;
            }

            if (!path.Collide)
            {
                if ((obj.State & ObjectInfoState.Contact) != 0 || (obj.State & ObjectInfoState.OnWalkable) != 0)
                {
                    if (CollidesWithSphere(globSphere, disp, radsum))
                        return StepSphereUp(transition, globSphere, disp, radsum);

                    if (path.NumSphere > 1)
                    {
                        // the first sphere's offset goes with the second sphere here, as it always has
                        if (CollidesWithSphere(globSphere1, disp1, radsum))
                            return SlideSphere(transition, globSphere1, disp, radsum, 1);
                    }
                }
                else if ((obj.State & ObjectInfoState.PathClipped) != 0)
                {
                    if (CollidesWithSphere(globSphere, disp, radsum))
                        return CollideWithPoint(transition, globSphere, disp, radsum, 0);
                }
                else
                {
                    if (CollidesWithSphere(globSphere, disp, radsum))
                        return LandOnCylinder(transition, globSphere, disp, radsum);

                    if (path.NumSphere > 1)
                    {
                        if (CollidesWithSphere(globSphere1, disp1, radsum))
                            return CollideWithPoint(transition, globSphere1, disp1, radsum, 1);
                    }
                }

                return TransitionState.OK;
            }

            if (CollidesWithSphere(globSphere, disp, radsum) || path.NumSphere > 1 && CollidesWithSphere(globSphere1, disp1, radsum))
            {
                var blockOffset = path.GetCurPosCheckPosBlockOffset();
                var movement = path.GlobalCurrCenter[0].Center - globSphere.Center - blockOffset;

                if (Math.Abs(movement.Z) < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                var timecheck = (Height + globSphere.Radius - disp.Z) / movement.Z;
                var offset = movement * timecheck;
                var offsetDispSum = offset + disp;

                if (radsum * radsum < offsetDispSum.Dot2D(offsetDispSum))
                    return TransitionState.OK;

                var t = (1.0f - timecheck) * path.WalkInterp;

                if (t >= path.WalkInterp || t < -0.1f)
                    return TransitionState.Collided;

                var pDist = globSphere.Center + offset;
                pDist.Z -= globSphere.Radius;

                var contactPlane = new Plane(Vector3.UnitZ, -Vector3.Dot(Vector3.UnitZ, pDist));

                transition.CollisionInfo.SetContactPlane(contactPlane, true);
                transition.CollisionInfo.ContactPlaneCellId = path.CheckPos.Cell;

                path.WalkInterp = t;
                path.AddOffsetToCheckPos(offset);

                return TransitionState.Adjusted;
            }

            return TransitionState.OK;
        }

        public readonly TransitionState CollideWithPoint(Transition transition, in Sphere checkPos, Vector3 disp, float radsum, int sphereNum)
        {
            var obj = transition.ObjectInfo;
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            var definite = CollisionNormal(transition, checkPos, disp, radsum, sphereNum, out var collisionNormal);

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            if ((obj.State & ObjectInfoState.PerfectClip) == 0)
            {
                collisions.SetCollisionNormal(collisionNormal);
                return TransitionState.Collided;
            }

            var globCenter = path.GlobalCurrCenter[0].Center;
            var movement = WorldPosition.GetBlockOffset(path.CurPos.Cell, path.CheckPos.Cell);
            movement += checkPos.Center - globCenter;

            var oldDisp = globCenter - LowPoint;
            radsum += PhysicsGlobals.Epsilon;

            var xyMoveLenSq = movement.LengthSquared2D();
            var xyDiff = -movement.Dot2D(oldDisp);
            var diffSq = xyDiff * xyDiff - (oldDisp.LengthSquared2D() - radsum * radsum) * xyMoveLenSq;
            var diff = (float)Math.Sqrt(diffSq);

            Vector3 scaledMovement, offset;
            float time;

            if (!definite)
            {
                if (Math.Abs(movement.Z) < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                if (movement.Z > 0.0f)
                {
                    collisionNormal = new Vector3(0, 0, -1.0f);
                    time = (movement.Z + checkPos.Radius) / movement.Z * -1.0f;
                }
                else
                {
                    collisionNormal = new Vector3(0, 0, 1.0f);
                    time = (checkPos.Radius + Height - movement.Z) / movement.Z;
                }

                scaledMovement = movement * time;

                var scaledLenSq = (scaledMovement + oldDisp).LengthSquared2D();

                if (scaledLenSq >= radsum * radsum)
                {
                    if (Math.Abs(xyMoveLenSq) < PhysicsGlobals.Epsilon)
                        return TransitionState.Collided;

                    if (diffSq >= 0.0f && xyMoveLenSq > PhysicsGlobals.Epsilon)
                    {
                        if (xyDiff - diff < 0.0f)
                            time = (float)((diff - movement.Dot2D(oldDisp)) / xyMoveLenSq);
                        else
                            time = (float)((xyDiff - diff) / xyMoveLenSq);

                        scaledMovement = movement * time;
                    }

                    collisionNormal = (scaledMovement + globCenter - LowPoint) / radsum;
                    collisionNormal.Z = 0.0f;
                }

                if (time < 0.0f || time > 1.0f)
                    return TransitionState.Collided;

                offset = globCenter - scaledMovement - checkPos.Center;
                path.AddOffsetToCheckPos(offset);
                collisions.SetCollisionNormal(collisionNormal);

                return TransitionState.Adjusted;
            }

            if (collisionNormal.Z != 0.0f)
            {
                if (Math.Abs(movement.Z) < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                if (movement.Z > 0.0f)
                    time = -((oldDisp.Z + checkPos.Radius) / movement.Z);
                else
                    time = (checkPos.Radius + Height - oldDisp.Z) / movement.Z;

                scaledMovement = movement * time;

                if (time < 0.0f || time > 1.0f)
                    return TransitionState.Collided;

                offset = globCenter + scaledMovement - checkPos.Center;
                path.AddOffsetToCheckPos(offset);
                collisions.SetCollisionNormal(collisionNormal);

                return TransitionState.Adjusted;
            }

            if (diffSq < 0.0f || xyMoveLenSq < PhysicsGlobals.Epsilon)
                return TransitionState.Collided;

            if (xyDiff - diff < 0.0f)
                time = (float)((diff - movement.Dot2D(oldDisp)) / xyMoveLenSq);
            else
                time = (float)((xyDiff - diff) / xyMoveLenSq);

            scaledMovement = movement * time;

            if (time < 0.0f || time > 1.0f)
                return TransitionState.Collided;

            collisionNormal = (scaledMovement + globCenter - LowPoint) / radsum;
            collisionNormal.Z = 0.0f;

            offset = globCenter + scaledMovement - checkPos.Center;
            path.AddOffsetToCheckPos(offset);
            collisions.SetCollisionNormal(collisionNormal);

            return TransitionState.Adjusted;
        }

        public readonly bool CollidesWithSphere(in Sphere checkPos, Vector3 disp, float radsum)
        {
            if (disp.X * disp.X + disp.Y * disp.Y <= radsum * radsum)
            {
                if (checkPos.Radius - PhysicsGlobals.Epsilon + Height * 0.5f >= Math.Abs(Height * 0.5f - disp.Z))
                    return true;
            }

            return false;
        }

        public readonly TransitionState LandOnCylinder(Transition transition, in Sphere checkPos, Vector3 disp, float radsum)
        {
            CollisionNormal(transition, checkPos, disp, radsum, 0, out var collisionNormal);

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            var path = transition.SpherePath;

            path.SetCollide(collisionNormal);
            path.WalkableAllowance = PhysicsGlobals.LandingZ;

            return TransitionState.Adjusted;
        }

        public readonly TransitionState SlideSphere(Transition transition, in Sphere checkPos, Vector3 disp, float radsum, int sphereNum)
        {
            CollisionNormal(transition, checkPos, disp, radsum, sphereNum, out var collisionNormal);

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            return Sphere.SlideSphere(checkPos, transition, ref collisionNormal, transition.SpherePath.GlobalCurrCenter[sphereNum].Center);
        }

        public readonly TransitionState StepSphereDown(Transition transition, in Sphere checkPos, Vector3 disp, float radsum)
        {
            var path = transition.SpherePath;

            ref var globSphere1 = ref path.GlobalSphere[1];
            var disp1 = Vector3.Zero;

            if (path.NumSphere > 1)
                disp1 = globSphere1.Center - LowPoint;

            if (CollidesWithSphere(checkPos, disp, radsum) || path.NumSphere > 1 && CollidesWithSphere(globSphere1, disp1, radsum))
            {
                var stepScale = path.StepDownAmt * path.WalkInterp;

                if (Math.Abs(stepScale) < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                var deltaz = Height + checkPos.Radius - disp.Z;
                var interp = (1.0f - deltaz / stepScale) * path.WalkInterp;

                if (interp >= path.WalkInterp || interp < -0.1f)
                    return TransitionState.Collided;

                var normal = Vector3.UnitZ;
                var contactPoint = new Vector3(checkPos.Center.X, checkPos.Center.Y, checkPos.Center.Z + (deltaz - checkPos.Radius));
                var contactPlane = new Plane(normal, -Vector3.Dot(normal, contactPoint));

                // the cell of the contact plane is left as it was
                transition.CollisionInfo.SetContactPlane(contactPlane, true);

                path.WalkInterp = interp;
                path.AddOffsetToCheckPos(new Vector3(0, 0, deltaz));

                return TransitionState.Adjusted;
            }

            return TransitionState.OK;
        }

        public readonly TransitionState StepSphereUp(Transition transition, in Sphere checkPos, Vector3 disp, float radsum)
        {
            var obj = transition.ObjectInfo;

            if (obj.StepUpHeight < checkPos.Radius + Height - disp.Z)
                return SlideSphere(transition, checkPos, disp, radsum, 0);

            CollisionNormal(transition, checkPos, disp, radsum, 0, out var collisionNormal);

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            var path = transition.SpherePath;

            var globalNormal = path.LocalSpacePos.LocalToGlobalVec(collisionNormal);

            if (transition.StepUp(globalNormal))
                return TransitionState.OK;

            return path.StepUpSlide(transition);
        }

        /// <summary>
        /// The direction to push a sphere of the transition away from the cylinder: sideways if its last good place was beside the
        /// cylinder, otherwise up or down.
        /// </summary>
        /// <returns>false if the sphere was beside the cylinder and not level with it</returns>
        public readonly bool CollisionNormal(Transition transition, in Sphere checkPos, Vector3 checkDisp, float radsum, int sphereNum, out Vector3 normal)
        {
            var disp = transition.SpherePath.GlobalCurrCenter[sphereNum].Center - LowPoint;

            if (radsum * radsum < disp.LengthSquared2D())
            {
                normal = new Vector3(disp.X, disp.Y, 0);

                return checkPos.Radius - PhysicsGlobals.Epsilon + Height * 0.5f >= Math.Abs(Height * 0.5f - disp.Z)
                    || Math.Abs(disp.Z - checkDisp.Z) <= PhysicsGlobals.Epsilon;
            }

            var normZ = (checkDisp.Z - disp.Z <= 0.0f) ? 1 : -1;
            normal = new Vector3(0, 0, normZ);

            return true;
        }

        public readonly bool Equals(CylSphere other)
        {
            return Height == other.Height && Radius == other.Radius && LowPoint == other.LowPoint;
        }

        public override readonly bool Equals(object obj)
        {
            return obj is CylSphere other && Equals(other);
        }

        public override readonly int GetHashCode()
        {
            return HashCode.Combine(LowPoint, Height, Radius);
        }
    }
}
