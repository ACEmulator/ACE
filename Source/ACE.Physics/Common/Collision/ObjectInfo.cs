using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What a transition knows of the object it moves.
    /// </summary>
    public sealed class ObjectInfo
    {
        public PhysicsObj Object;
        public ObjectInfoState State;
        public float Scale;
        public float StepUpHeight;
        public float StepDownHeight;
        public bool Ethereal;
        public bool StepDown;
        public uint TargetId;

        public float GetWalkableZ()
        {
            return Object.GetWalkableZ();
        }

        public void Init(PhysicsObj obj, ObjectInfoState state)
        {
            Object = obj;
            State = state;
            Scale = Object.Scale;
            StepUpHeight = Object.GetStepUpHeight();
            StepDownHeight = Object.GetStepDownHeight();
            Ethereal = (Object.State & PhysicsState.Ethereal) != 0;
            StepDown = (Object.State & PhysicsState.Missile) == 0;

            var weenie = Object.WeenieObj;

            if (weenie.IsImpenetrable)
                State |= ObjectInfoState.IsImpenetrable;

            if (weenie.IsPlayer)
                State |= ObjectInfoState.IsPlayer;

            if (weenie.IsPK)
                State |= ObjectInfoState.IsPK;

            if (weenie.IsPKLite)
                State |= ObjectInfoState.IsPKLite;

            if (obj.ProjectileTarget != null)
                TargetId = obj.ProjectileTarget.Id;
        }

        public bool IsValidWalkable(Vector3 normal)
        {
            return PhysicsObj.IsValidWalkable(normal);
        }

        /// <summary>
        /// Whether the moving object and the other pass through each other because one of them is a missile.
        /// </summary>
        public bool MissileIgnore(PhysicsObj collideObj)
        {
            if ((collideObj.State & PhysicsState.Missile) != 0)
            {
                // retail: a mover passes through every missile. A server stops a player at a missile that is aimed at it or at nothing,
                // so that a hit is found from both sides. A client does not know what a missile is aimed at
                if (!Object.IsPlayer || !Object.World.IsServer)
                    return true;

                if (collideObj.ProjectileTarget == null || collideObj.ProjectileTarget == Object)
                    return false;

                return true;
            }

            if ((Object.State & PhysicsState.Missile) != 0)
            {
                if (collideObj.HasWeenie && collideObj.Id != TargetId)
                {
                    if ((collideObj.State & PhysicsState.Ethereal) != 0 || TargetId != 0 && collideObj.WeenieObj.IsCreature)
                        return true;
                }
            }

            return false;
        }

        public void StopVelocity()
        {
            Object.SetVelocity(Vector3.Zero, false);
        }

        public TransitionState ValidateWalkable(in Sphere checkPos, Plane contactPlane, bool isWater, float waterDepth, Transition transition, uint landCellId)
        {
            var path = transition.SpherePath;
            var collision = transition.CollisionInfo;

            if ((State & ObjectInfoState.IsViewer) != 0)
            {
                var dist = Vector3.Dot(checkPos.Center, contactPlane.Normal) + contactPlane.D - checkPos.Radius;

                if (dist > -PhysicsGlobals.Epsilon)
                    return TransitionState.OK;

                var offset = checkPos.Center - path.GlobalCurrCenter[0].Center;
                var angle = dist / Vector3.Dot(offset, contactPlane.Normal);

                if ((angle <= 0.0f || angle > 1.0f) && path.HasBeginPos && (path.BeginPos.Cell & 0xFFFF) >= 0x100)
                    return TransitionState.OK;

                path.AddOffsetToCheckPos(offset * -angle);

                collision.SetCollisionNormal(contactPlane.Normal);
                collision.CollidedWithEnvironment = true;

                return TransitionState.Adjusted;
            }
            else
            {
                var dist = Vector3.Dot(checkPos.Center - new Vector3(0, 0, checkPos.Radius), contactPlane.Normal) + contactPlane.D + waterDepth;

                if (dist >= -PhysicsGlobals.Epsilon)
                {
                    if (dist > PhysicsGlobals.Epsilon)
                        return TransitionState.OK;

                    if (path.StepDown || (State & ObjectInfoState.OnWalkable) == 0 || PhysicsObj.IsValidWalkable(contactPlane.Normal))
                    {
                        collision.SetContactPlane(contactPlane, isWater);
                        collision.ContactPlaneCellId = landCellId;
                    }

                    if ((State & ObjectInfoState.Contact) == 0 && !path.StepDown)
                    {
                        collision.SetCollisionNormal(contactPlane.Normal);
                        collision.CollidedWithEnvironment = true;
                    }

                    return TransitionState.OK;
                }
                else
                {
                    if (path.CheckWalkable)
                        return TransitionState.Collided;

                    var zDist = dist / contactPlane.Normal.Z;

                    if (path.StepDown || (State & ObjectInfoState.OnWalkable) == 0 || PhysicsObj.IsValidWalkable(contactPlane.Normal))
                    {
                        collision.SetContactPlane(contactPlane, isWater);
                        collision.ContactPlaneCellId = landCellId;

                        if (path.StepDown)
                        {
                            var interp = (1.0f - -1.0f / (path.StepDownAmt * path.WalkInterp) * zDist) * path.WalkInterp;

                            if (interp >= path.WalkInterp || interp < -0.1f)
                                return TransitionState.Collided;

                            path.WalkInterp = interp;
                        }

                        var offset = new Vector3(0, 0, -zDist);
                        path.AddOffsetToCheckPos(offset);
                    }

                    if ((State & ObjectInfoState.Contact) == 0 && !path.StepDown)
                    {
                        collision.SetCollisionNormal(contactPlane.Normal);
                        collision.CollidedWithEnvironment = true;
                    }

                    return TransitionState.Adjusted;
                }
            }
        }

        public void Reset()
        {
            Object = null;
            State = 0;
            Scale = 0;
            StepUpHeight = 0;
            StepDownHeight = 0;
            Ethereal = false;
            StepDown = false;
            TargetId = 0;
        }
    }
}
