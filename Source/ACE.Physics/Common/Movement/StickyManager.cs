using System;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Keeps an object beside the object it is stuck to, as a creature is to the one it fights: every update moves it towards the target and turns it to face it.
    /// The hold lasts a second and is then dropped.
    /// </summary>
    public sealed class StickyManager
    {
        public const float StickyRadius = 0.3f;
        public const float StickyTime = 1.0f;

        public readonly PhysicsObj PhysicsObj;

        public uint TargetId;
        public float TargetRadius;
        public WorldPosition TargetPosition;

        /// <summary>
        /// Whether the target has told where it is.
        /// </summary>
        public bool Initialized;

        public double StickyTimeoutTime;

        public StickyManager(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        public void ClearTarget()
        {
            if (TargetId == 0)
                return;

            TargetId = 0;
            Initialized = false;

            PhysicsObj.ClearTarget();
            PhysicsObj.CancelMoveTo();
        }

        public void HandleExitWorld()
        {
            ClearTarget();
        }

        public void HandleUpdateTarget(in TargetInfo targetInfo)
        {
            if (targetInfo.ObjectId != TargetId)
                return;

            if (targetInfo.Status == TargetStatus.OK)
            {
                Initialized = true;
                TargetPosition = targetInfo.TargetPosition;
            }
            else if (TargetId != 0)
                ClearTarget();
        }

        public void StickTo(uint objectId, float targetRadius, float targetHeight)
        {
            if (TargetId != 0)
                ClearTarget();

            TargetId = objectId;
            Initialized = false;
            TargetRadius = targetRadius;
            StickyTimeoutTime = PhysicsObj.World.CurrentTime + StickyTime;

            PhysicsObj.SetTarget(0, objectId, 0.5f, 0.5f);
        }

        public void UseTime()
        {
            if (PhysicsObj.World.CurrentTime > StickyTimeoutTime)
                ClearTarget();
        }

        /// <summary>
        /// Replaces the offset of this update: towards the target, as far as five times the object's speed allows and no nearer than the sticky radius, and turned to face it.
        /// </summary>
        public void AdjustOffset(ref WorldFrame offset, double quantum)
        {
            if (TargetId == 0 || !Initialized)
                return;

            var target = PhysicsObj.World.GetObject(TargetId);
            var targetPosition = target == null ? TargetPosition : target.Position;

            offset.Origin = PhysicsObj.Position.GetOffset(targetPosition);
            offset.Origin = PhysicsObj.Position.GlobalToLocalVec(offset.Origin);
            offset.Origin.Z = 0.0f;

            var radius = PhysicsObj.GetRadius();
            var dist = WorldPosition.CylinderDistanceNoZ(radius, PhysicsObj.Position, TargetRadius, targetPosition) - StickyRadius;

            if (VectorExtensions.NormalizeCheckSmall(ref offset.Origin))
                offset.Origin = Vector3.Zero;

            var speed = PhysicsObj.GetMotionInterp().GetMaxSpeed() * 5.0f;

            if (speed < PhysicsGlobals.Epsilon)
                speed = 15.0f;

            var delta = speed * (float)quantum;

            if (delta >= Math.Abs(dist))
                delta = dist;

            offset.Origin *= delta;

            var curHeading = PhysicsObj.Position.Frame.GetHeading();
            var targetHeading = PhysicsObj.Position.Heading(targetPosition);
            var heading = targetHeading - curHeading;

            if (Math.Abs(heading) < PhysicsGlobals.Epsilon)
                heading = 0.0f;

            if (heading < -PhysicsGlobals.Epsilon)
                heading += 360.0f;

            offset.SetHeading(heading);
        }
    }
}
