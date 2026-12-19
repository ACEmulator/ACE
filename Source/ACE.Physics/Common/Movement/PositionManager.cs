using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// What changes the step an object takes in an update, besides its own motion: being brought to a reported place, being stuck to another object,
    /// and being held near a place. Each part is made when it is first used.
    /// </summary>
    public sealed class PositionManager
    {
        public readonly PhysicsObj PhysicsObj;

        public InterpolationManager InterpolationManager;
        public StickyManager StickyManager;
        public ConstraintManager ConstraintManager;

        public PositionManager(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        public void AdjustOffset(ref WorldFrame frame, double quantum)
        {
            if (InterpolationManager != null)
                InterpolationManager.AdjustOffset(ref frame, quantum);

            if (StickyManager != null)
                StickyManager.AdjustOffset(ref frame, quantum);

            if (ConstraintManager != null)
                ConstraintManager.AdjustOffset(ref frame, quantum);
        }

        public void ConstrainTo(in WorldPosition position, float startDistance, float maxDistance)
        {
            ConstraintManager ??= new ConstraintManager(PhysicsObj);

            ConstraintManager.ConstrainTo(position, startDistance, maxDistance);
        }

        public uint GetStickyObjectId()
        {
            return StickyManager == null ? 0 : StickyManager.TargetId;
        }

        public void HandleUpdateTarget(in TargetInfo targetInfo)
        {
            if (StickyManager != null)
                StickyManager.HandleUpdateTarget(targetInfo);
        }

        public void InterpolateTo(in WorldPosition position, bool keepHeading)
        {
            InterpolationManager ??= new InterpolationManager(PhysicsObj);

            InterpolationManager.InterpolateTo(position, keepHeading);
        }

        public bool IsFullyConstrained()
        {
            return ConstraintManager != null && ConstraintManager.IsFullyConstrained();
        }

        public bool IsInterpolating()
        {
            return InterpolationManager != null && InterpolationManager.IsInterpolating();
        }

        public void StickTo(uint objectId, float radius, float height)
        {
            StickyManager ??= new StickyManager(PhysicsObj);

            StickyManager.StickTo(objectId, radius, height);
        }

        public void StopInterpolating()
        {
            if (InterpolationManager != null)
                InterpolationManager.StopInterpolating();
        }

        public void Unconstrain()
        {
            if (ConstraintManager != null)
                ConstraintManager.Unconstrain();
        }

        public void Unstick()
        {
            if (StickyManager != null)
                StickyManager.HandleExitWorld();
        }

        public void UseTime()
        {
            if (InterpolationManager != null)
                InterpolationManager.UseTime();

            if (StickyManager != null)
                StickyManager.UseTime();
        }
    }
}
