using System;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

using Plane = System.Numerics.Plane;

namespace ACE.Physics.Common
{
    public struct Sphere : IEquatable<Sphere>
    {
        private const double ThresholdMed = 0.333333;
        private const double ThresholdHigh = 0.666667;

        public Vector3 Center;
        public float Radius;

        public Sphere(Vector3 center, float radius)
        {
            Center = center;
            Radius = radius;
        }

        public Sphere(DatLoader.Entity.Sphere sphere)
        {
            Center = sphere.Origin;
            Radius = sphere.Radius;
        }

        /// <summary>
        /// The sphere that stands in for an object that has none: a small one resting on the ground.
        /// </summary>
        public static Sphere Dummy => new Sphere(new Vector3(0, 0, PhysicsGlobals.DummySphereRadius), PhysicsGlobals.DummySphereRadius);

        /// <summary>
        /// Where an attack that sweeps between two directions, at a height, strikes a target: nowhere, or the part of the target it reaches.
        /// </summary>
        public static Quadrant Attack(in WorldPosition targetPos, float targetRadius, float targetHeight, in WorldPosition attackPos, Vector2 left, Vector2 right, float attackRadius, float attackHeight)
        {
            var center = attackPos.LocalToLocal(targetPos, Vector3.Zero);

            if (attackHeight < 0.0f || attackHeight > targetHeight)
                return Quadrant.None;

            var radsum = targetRadius + attackRadius;

            var distSq = center.LengthSquared2D();
            if (distSq > radsum * radsum)
                return Quadrant.None;

            if (Math.Abs(center.Z) > radsum)
                return Quadrant.None;

            var hitLoc = targetPos.LocalToLocal(attackPos, Vector3.Zero);

            var quadrant = hitLoc.X >= 0.0f ? Quadrant.Right : Quadrant.Left;

            quadrant |= hitLoc.Y >= 0.0f ? Quadrant.Front : Quadrant.Back;

            if (attackHeight < targetHeight * ThresholdMed)
                quadrant |= Quadrant.Low;
            else if (attackHeight < targetHeight * ThresholdHigh)
                quadrant |= Quadrant.Medium;
            else
                quadrant |= Quadrant.High;

            var attack_ht = center.Y * left.X - center.X * left.Y;
            var right_dist = center.X * right.Y - center.Y * right.X;

            if (attack_ht <= 0.0f && right_dist <= 0.0f)
                return quadrant;

            if (left.X * right.Y - left.Y * right.X >= 0.0f)
            {
                if (right_dist * attack_ht <= 0.0f || attack_ht <= targetRadius || right_dist <= targetRadius)
                    return quadrant;
                else
                    return Quadrant.None;
            }

            if (attack_ht < 0.0f)
            {
                if (right_dist <= targetRadius)
                    return quadrant;
                else
                    return Quadrant.None;
            }

            if (right_dist >= 0.0f)
            {
                if (distSq <= targetRadius * targetRadius)
                    return quadrant;
                else
                    return Quadrant.None;
            }

            if (attack_ht <= targetRadius)
                return quadrant;
            else
                return Quadrant.None;
        }

        /// <summary>
        /// Whether two spheres touch, given the line between their centres and the sum of their radii.
        /// </summary>
        public static bool CollidesWithSphere(Vector3 disp, float radsum)
        {
            return disp.LengthSquared() <= radsum * radsum;
        }

        /// <summary>
        /// When a moving sphere meets a still one, as a part of the movement, or -1 when it does not.
        /// </summary>
        public static double FindTimeOfCollision(Vector3 movement, Vector3 spherePos, float radSum)
        {
            var distSq = movement.LengthSquared();
            if (distSq < PhysicsGlobals.Epsilon) return -1;

            var nonCollide = spherePos.LengthSquared() - radSum * radSum;
            if (nonCollide < PhysicsGlobals.Epsilon) return -1;

            var similar = -Vector3.Dot(spherePos, movement);
            var nonCollideB = similar * similar - nonCollide * distSq;
            if (nonCollideB < 0) return -1;

            var cDist = Math.Sqrt(nonCollideB);
            if (similar - cDist < 0)
                return (cDist + similar) / distSq;
            else
                return (similar - cDist) / distSq;
        }

        public readonly bool Intersects(in Sphere sphere)
        {
            var delta = sphere.Center - Center;
            var radSum = Radius + sphere.Radius;
            return delta.LengthSquared() < radSum * radSum;
        }

        /// <summary>
        /// Whether a ray that starts outside the sphere meets it, and how far along.
        /// </summary>
        public readonly bool SphereIntersectsRay(in Ray ray, out double timeOfIntersection)
        {
            timeOfIntersection = 0;

            var distSq = ray.Dir.LengthSquared();
            if (distSq < PhysicsGlobals.Epsilon) return false;

            var delta = ray.Point - Center;
            var c = delta.LengthSquared() - Radius * Radius;
            if (c <= 0) return false;

            var b = -Vector3.Dot(delta, ray.Dir);
            var d = b * b - c * distSq;
            if (d < 0) return false;

            var dist = Math.Sqrt(d);
            if (b <= dist)
                timeOfIntersection = (b + dist) / distSq;
            else
                timeOfIntersection = (b - dist) / distSq;

            return true;
        }

        // What follows checks the spheres of a transition against this sphere, as a part of some object. In each, center and radius
        // are this sphere's, in the space of the landblock of the place being checked.

        public readonly TransitionState IntersectsSphere(in WorldPosition position, float scale, Transition transition, bool isCreature)
        {
            var globPos = transition.SpherePath.CheckPos.LocalToGlobal(position, Center * scale);

            return IntersectsSphere(globPos, Radius * scale, transition, isCreature);
        }

        public readonly TransitionState IntersectsSphere(Transition transition, bool isCreature)
        {
            return IntersectsSphere(Center, Radius, transition, isCreature);
        }

        public static TransitionState IntersectsSphere(Vector3 center, float radius, Transition transition, bool isCreature)
        {
            var path = transition.SpherePath;

            ref var globSphere = ref path.GlobalSphere[0];
            var disp = globSphere.Center - center;

            // the second sphere, read only when the path has two
            ref var globSphere1 = ref path.GlobalSphere[1];
            var disp1 = Vector3.Zero;

            if (path.NumSphere > 1)
                disp1 = globSphere1.Center - center;

            var radsum = globSphere.Radius + radius - PhysicsGlobals.Epsilon;

            if (path.ObstructionEthereal || path.InsertType == InsertType.Placement)
            {
                if (disp.LengthSquared() <= radsum * radsum)
                    return TransitionState.Collided;

                if (path.NumSphere > 1)
                {
                    if (CollidesWithSphere(disp1, radsum))
                        return TransitionState.Collided;
                }

                return TransitionState.OK;
            }

            if (path.StepDown)
            {
                if (isCreature)
                    return TransitionState.OK;

                return StepSphereDown(center, radius, transition, ref disp, radsum);
            }

            if (path.CheckWalkable)
            {
                if (CollidesWithSphere(disp, radsum))
                    return TransitionState.Collided;

                if (path.NumSphere > 1)
                {
                    if (CollidesWithSphere(disp1, radsum))
                        return TransitionState.Collided;
                }

                return TransitionState.OK;
            }

            if (!path.Collide)
            {
                var state = transition.ObjectInfo.State;

                if ((state & ObjectInfoState.Contact) != 0 || (state & ObjectInfoState.OnWalkable) != 0)
                {
                    if (CollidesWithSphere(disp, radsum))
                        return StepSphereUp(center, transition, disp, radsum);

                    if (path.NumSphere > 1)
                    {
                        if (CollidesWithSphere(disp1, radsum))
                            return SlideSphere(center, transition, globSphere1, 1);
                    }

                    return TransitionState.OK;
                }
                else if ((state & ObjectInfoState.PathClipped) != 0)
                {
                    if (CollidesWithSphere(disp, radsum))
                        return CollideWithPoint(center, transition, globSphere, radsum, 0);
                }
                else
                {
                    if (CollidesWithSphere(disp, radsum))
                        return LandOnSphere(center, transition);

                    if (path.NumSphere > 1)
                    {
                        if (CollidesWithSphere(disp1, radsum))
                            return CollideWithPoint(center, transition, globSphere1, radsum, 1);
                    }
                }

                return TransitionState.OK;
            }

            if (isCreature)
                return TransitionState.OK;

            if (!CollidesWithSphere(disp, radsum))
            {
                if (path.NumSphere <= 1 || !CollidesWithSphere(disp1, radsum))
                    return TransitionState.OK;
            }

            // how far along the movement the spheres first touch
            var blockOffset = path.GetCurPosCheckPosBlockOffset();
            var movement = path.GlobalCurrCenter[0].Center - globSphere.Center - blockOffset;

            radsum += PhysicsGlobals.Epsilon;

            var lenSq = movement.LengthSquared();
            var diff = -Vector3.Dot(movement, disp);

            if (Math.Abs(lenSq) < PhysicsGlobals.Epsilon)
                return TransitionState.Collided;

            var t = Math.Sqrt(diff * diff - (disp.LengthSquared() - radsum * radsum) * lenSq) + diff;

            if (t > 1)
                t = diff * 2 - t;

            var time = (float)t / lenSq;
            var timecheck = (1 - time) * path.WalkInterp;

            if (timecheck >= path.WalkInterp || timecheck < -0.1f)
                return TransitionState.Collided;

            movement *= time;
            disp = (disp + movement) / radsum;

            if (!path.IsWalkableAllowable(disp.Z))
                return TransitionState.OK;

            var disp2 = globSphere.Center - disp * globSphere.Radius;

            var contactPlane = new Plane(disp, -Vector3.Dot(disp, disp2));
            transition.CollisionInfo.SetContactPlane(contactPlane, true);
            transition.CollisionInfo.ContactPlaneCellId = path.CheckPos.Cell;

            path.WalkInterp = timecheck;
            path.AddOffsetToCheckPos(movement);

            return TransitionState.Adjusted;
        }

        public static TransitionState CollideWithPoint(Vector3 center, Transition transition, in Sphere checkPos, float radsum, int sphereNum)
        {
            var obj = transition.ObjectInfo;
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            var gCenter = path.GlobalCurrCenter[sphereNum].Center;
            var globalOffset = gCenter - center;

            if ((obj.State & ObjectInfoState.PerfectClip) != 0)
            {
                var blockOffset = WorldPosition.GetBlockOffset(path.CurPos.Cell, path.CheckPos.Cell);
                var checkOffset = checkPos.Center - gCenter + blockOffset;
                radsum += PhysicsGlobals.Epsilon;

                var collisionTime = FindTimeOfCollision(checkOffset, globalOffset, radsum);

                if (collisionTime < PhysicsGlobals.Epsilon || collisionTime > 1.0f)
                    return TransitionState.Collided;

                var collisionOffset = checkOffset * (float)collisionTime - checkOffset;
                var oldDisp = collisionOffset + checkPos.Center - center;
                var invRad = 1.0f / radsum;
                var collisionNormal = oldDisp * invRad;

                collisions.SetCollisionNormal(collisionNormal);
                path.AddOffsetToCheckPos(collisionOffset);

                return TransitionState.Adjusted;
            }
            else
            {
                if (!VectorExtensions.NormalizeCheckSmall(ref globalOffset))
                    collisions.SetCollisionNormal(globalOffset);

                return TransitionState.Collided;
            }
        }

        public static TransitionState LandOnSphere(Vector3 center, Transition transition)
        {
            var path = transition.SpherePath;

            var collisionNormal = path.GlobalCurrCenter[0].Center - center;

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            path.SetCollide(collisionNormal);
            path.WalkableAllowance = PhysicsGlobals.LandingZ;

            return TransitionState.Adjusted;
        }

        public static TransitionState SlideSphere(Vector3 center, Transition transition, Vector3 disp, int sphereNum)
        {
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            ref var globSphere = ref path.GlobalSphere[sphereNum];

            var collisionNormal = path.GlobalCurrCenter[sphereNum].Center - center;

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            collisions.SetCollisionNormal(collisionNormal);

            var contactPlane = collisions.ContactPlaneValid ? collisions.ContactPlane : collisions.LastKnownContactPlane;

            var skidDir = contactPlane.Normal;
            var direction = Vector3.Cross(collisionNormal, skidDir);

            var blockOffset = WorldPosition.GetBlockOffset(path.CurPos.Cell, path.CheckPos.Cell);
            var globOffset = globSphere.Center - path.GlobalCurrCenter[sphereNum].Center + blockOffset;
            var dirLenSq = direction.LengthSquared();

            if (dirLenSq >= PhysicsGlobals.Epsilon)
            {
                skidDir = Vector3.Dot(globOffset, direction) * direction;

                var invDirLenSq = 1.0f / dirLenSq;
                skidDir *= invDirLenSq;
                direction = skidDir;

                if (direction.LengthSquared() < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                direction -= globOffset;

                path.AddOffsetToCheckPos(direction);

                return TransitionState.Slid;
            }

            if (Vector3.Dot(skidDir, disp) < 0.0f)
                return TransitionState.Collided;

            direction = -Vector3.Dot(globOffset, collisionNormal) * collisionNormal;
            path.AddOffsetToCheckPos(direction);

            return TransitionState.Slid;
        }

        public static TransitionState SlideSphere(Vector3 center, Transition transition, in Sphere checkPos, int sphereNum)
        {
            var globalCenter = transition.SpherePath.GlobalCurrCenter[sphereNum].Center;

            var collisionNormal = globalCenter - center;

            if (VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                return TransitionState.Collided;

            return SlideSphere(checkPos, transition, ref collisionNormal, globalCenter);
        }

        /// <summary>
        /// Slides a sphere of the transition along what it hit. The normal may come back changed.
        /// </summary>
        /// <param name="checkPos">the sphere at the place being checked</param>
        /// <param name="currPos">its center at the last good place</param>
        public static TransitionState SlideSphere(in Sphere checkPos, Transition transition, ref Vector3 collisionNormal, Vector3 currPos)
        {
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            if (collisionNormal.Equals(Vector3.Zero))
            {
                var halfOffset = (currPos - checkPos.Center) * 0.5f;
                path.AddOffsetToCheckPos(halfOffset);

                return TransitionState.Adjusted;
            }

            collisions.SetCollisionNormal(collisionNormal);

            var blockOffset = WorldPosition.GetBlockOffset(path.CurPos.Cell, path.CheckPos.Cell);
            var gDelta = blockOffset + (checkPos.Center - currPos);

            var contactPlane = collisions.ContactPlaneValid ? collisions.ContactPlane : collisions.LastKnownContactPlane;
            var direction = Vector3.Cross(collisionNormal, contactPlane.Normal);
            var dirLenSq = direction.LengthSquared();

            if (dirLenSq >= PhysicsGlobals.Epsilon)
            {
                var diff = Vector3.Dot(direction, gDelta);
                var invDirLenSq = 1.0f / dirLenSq;
                var offset = direction * diff * invDirLenSq;

                if (offset.LengthSquared() < PhysicsGlobals.Epsilon)
                    return TransitionState.Collided;

                offset -= gDelta;
                path.AddOffsetToCheckPos(offset);

                return TransitionState.Slid;
            }

            if (Vector3.Dot(collisionNormal, contactPlane.Normal) >= 0.0f)
            {
                var diff = Vector3.Dot(collisionNormal, gDelta);
                var offset = -collisionNormal * diff;

                path.AddOffsetToCheckPos(offset);

                return TransitionState.Slid;
            }

            collisionNormal = -gDelta;

            if (!VectorExtensions.NormalizeCheckSmall(ref collisionNormal))
                collisions.SetCollisionNormal(collisionNormal);

            return TransitionState.OK;
        }

        public static TransitionState StepSphereDown(Vector3 center, float radius, Transition transition, ref Vector3 disp, float radsum)
        {
            var path = transition.SpherePath;
            var collisions = transition.CollisionInfo;

            if (!CollidesWithSphere(disp, radsum))
            {
                if (path.NumSphere <= 1)
                    return TransitionState.OK;

                var disp1 = path.GlobalSphere[1].Center - center;

                if (!CollidesWithSphere(disp1, radsum))
                    return TransitionState.OK;
            }

            var stepDown = path.StepDownAmt * path.WalkInterp;

            if (Math.Abs(stepDown) < PhysicsGlobals.Epsilon)
                return TransitionState.Collided;

            radsum += PhysicsGlobals.Epsilon;

            var val = Math.Sqrt(radsum * radsum - (disp.X * disp.X + disp.Y * disp.Y));
            var scaledStep = (float)(val - disp.Z) / stepDown;
            var timecheck = (1.0f - scaledStep) * path.WalkInterp;

            if (timecheck >= path.WalkInterp || timecheck < -0.1f)
                return TransitionState.Collided;

            var interp = stepDown * scaledStep;
            var invRadSum = 1.0f / radsum;

            disp = new Vector3(disp.X, disp.Y, disp.Z + interp) * invRadSum;

            // Not a number when it was the mover's second sphere that touched: the first is beside this one, and never comes to rest on it.
            // Retail's comparison takes that for "too steep" as well (00536E65).
            if (!(disp.Z > path.WalkableAllowance))
                return TransitionState.OK;

            var scaledDisp = disp * radius + center;

            var restPlane = new Plane(disp, -Vector3.Dot(disp, scaledDisp));

            collisions.SetContactPlane(restPlane, true);
            collisions.ContactPlaneCellId = path.CheckPos.Cell;
            path.WalkInterp = timecheck;

            var offset = new Vector3(0, 0, interp);
            path.AddOffsetToCheckPos(offset);

            return TransitionState.Adjusted;
        }

        public static TransitionState StepSphereUp(Vector3 center, Transition transition, Vector3 disp, float radsum)
        {
            radsum += PhysicsGlobals.Epsilon;

            if (transition.ObjectInfo.StepUpHeight < radsum - disp.Z)
                return SlideSphere(center, transition, disp, 0);

            var globCenter = transition.SpherePath.GlobalCurrCenter[0].Center;

            var collisionNormal = globCenter - center;

            if (transition.StepUp(collisionNormal))
                return TransitionState.OK;

            return transition.SpherePath.StepUpSlide(transition);
        }

        public readonly bool Equals(Sphere other)
        {
            return Center.X == other.Center.X && Center.Y == other.Center.Y && Center.Z == other.Center.Z && Radius == other.Radius;
        }

        public override readonly bool Equals(object obj)
        {
            return obj is Sphere other && Equals(other);
        }

        public override readonly int GetHashCode()
        {
            return HashCode.Combine(Center, Radius);
        }

        public override readonly string ToString()
        {
            return $"Center: {Center} Radius: {Radius}";
        }
    }
}
