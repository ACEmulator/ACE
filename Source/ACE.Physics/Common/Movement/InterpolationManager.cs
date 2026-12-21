using System.Collections.Generic;
using System.Numerics;

using ACE.Entity;

namespace ACE.Physics.Common
{
    /// <summary>
    /// Brings an object smoothly to the places it is reported at, as a client does with the objects the server tells it about.
    /// When the object does not get there, it is put there.<para />
    /// A server has no use for it, and ACE.Server's own could not run: its queue was never made. Where that one and the decompiled client differ,
    /// this follows the client.
    /// </summary>
    public sealed class InterpolationManager
    {
        public const float LargeDistance = 999999.0f;
        public const float MaxInterpolatedVelocity = 7.5f;

        private const int MaxNodes = 20;

        public readonly PhysicsObj PhysicsObj;

        /// <summary>
        /// The places to go to, the next one first.
        /// </summary>
        public readonly List<InterpolationNode> PositionQueue = new List<InterpolationNode>();

        public bool KeepHeading;
        public int FrameCounter;
        public float OriginalDistance = LargeDistance;
        public float ProgressQuantum;
        public int NodeFailCounter;
        public WorldPosition BlipToPosition;

        /// <summary>
        /// Whether the speed limit follows the speed the object runs at now, and not the most it could run at.
        /// </summary>
        public bool UseAdjustedSpeed = true;

        public InterpolationManager(PhysicsObj obj)
        {
            PhysicsObj = obj;
        }

        public void InterpolateTo(in WorldPosition position, bool keepHeading)
        {
            var last = PositionQueue.Count - 1;

            var dest = last >= 0 && PositionQueue[last].Type == InterpolationNodeType.PositionType ? PositionQueue[last].Position : PhysicsObj.Position;

            var dist = dest.Distance(position);

            if (PhysicsObj.GetAutonomyBlipDistance() >= dist)
            {
                if (PhysicsObj.Position.Distance(position) > 0.05f)
                {
                    while (PositionQueue.Count > 0)
                    {
                        var lastNode = PositionQueue[PositionQueue.Count - 1];

                        if (lastNode.Type != InterpolationNodeType.PositionType || lastNode.Position.Distance(position) >= 0.05f)
                            break;

                        PositionQueue.RemoveAt(PositionQueue.Count - 1);
                    }

                    while (PositionQueue.Count >= MaxNodes)
                        PositionQueue.RemoveAt(0);

                    KeepHeading = keepHeading;

                    var interpolationNode = new InterpolationNode(InterpolationNodeType.PositionType, position);

                    if (keepHeading)
                        interpolationNode.Position.Frame.SetHeading(PhysicsObj.GetHeading());

                    PositionQueue.Add(interpolationNode);
                }
                else
                {
                    if (!keepHeading)
                        PhysicsObj.SetHeading(position.Frame.GetHeading(), true);

                    StopInterpolating();
                }
            }
            else
            {
                // too far to be walked: the object is put there at its next update. The client goes by the heading choice of the request before.
                var interpolationNode = new InterpolationNode(InterpolationNodeType.PositionType, position);

                if (KeepHeading)
                    interpolationNode.Position.Frame.SetHeading(PhysicsObj.GetHeading());

                PositionQueue.Add(interpolationNode);

                NodeFailCounter = 4;
            }
        }

        public bool IsInterpolating()
        {
            return PositionQueue.Count > 0;
        }

        private void NodeCompleted(bool success)
        {
            FrameCounter = 0;
            ProgressQuantum = 0.0f;

            if (PositionQueue.Count > 1)
            {
                var next = PositionQueue[1];

                if (next.Type == InterpolationNodeType.PositionType)
                    OriginalDistance = PhysicsObj.Position.Distance(next.Position);
                else if (!success)
                    BlipToPosition = PositionQueue[0].Position;
            }
            else
            {
                OriginalDistance = LargeDistance;

                if (!success)
                {
                    if (PositionQueue.Count == 0)
                        return;

                    BlipToPosition = PositionQueue[0].Position;
                }
                else
                    StopInterpolating();
            }

            if (PositionQueue.Count > 0)
                PositionQueue.RemoveAt(0);
        }

        public void StopInterpolating()
        {
            PositionQueue.Clear();

            OriginalDistance = LargeDistance;
            FrameCounter = 0;
            ProgressQuantum = 0.0f;
            NodeFailCounter = 0;
        }

        public void UseTime()
        {
            if (NodeFailCounter > 3 || PositionQueue.Count == 0)
            {
                if (NodeFailCounter <= 0)
                    return;

                // the object did not get there: it is put there
                if (PositionQueue.Count > 0)
                {
                    var last = PositionQueue[PositionQueue.Count - 1];

                    if (last.Type != InterpolationNodeType.JumpType && last.Type != InterpolationNodeType.VelocityType)
                    {
                        if (PhysicsObj.SetPositionSimple(last.Position, true) != SetPositionError.OK)
                            return;

                        StopInterpolating();
                        return;
                    }

                    for (var i = PositionQueue.Count - 1; i >= 0; --i)
                    {
                        var node = PositionQueue[i];

                        if (node.Type == InterpolationNodeType.PositionType)
                        {
                            if (PhysicsObj.SetPositionSimple(node.Position, true) != SetPositionError.OK)
                                return;

                            PhysicsObj.SetVelocity(last.Velocity, true);

                            StopInterpolating();
                            return;
                        }
                    }
                }

                if (PhysicsObj.SetPositionSimple(BlipToPosition, true) != SetPositionError.OK)
                    return;

                StopInterpolating();
                return;
            }

            var first = PositionQueue[0];

            switch (first.Type)
            {
                case InterpolationNodeType.JumpType:
                    NodeCompleted(true);
                    break;

                case InterpolationNodeType.VelocityType:
                    PhysicsObj.SetVelocity(first.Velocity, true);
                    NodeCompleted(true);
                    break;
            }
        }

        /// <summary>
        /// Replaces the offset of this update with a step towards the next place, no longer than twice the object's speed allows.
        /// Five updates without enough progress count as a failure of the place.
        /// </summary>
        public void AdjustOffset(ref WorldFrame frame, double quantum)
        {
            if (PositionQueue.Count == 0 || (PhysicsObj.TransientState & TransientStateFlags.Contact) == 0)
                return;

            var first = PositionQueue[0];

            if (first.Type == InterpolationNodeType.JumpType || first.Type == InterpolationNodeType.VelocityType)
                return;

            var dist = PhysicsObj.Position.Distance(first.Position);

            if (dist < 0.05f)
            {
                NodeCompleted(true);
                return;
            }

            var minterp = PhysicsObj.GetMotionInterp();

            var maxSpeed = UseAdjustedSpeed ? minterp.GetAdjustedMaxSpeed() * 2.0f : minterp.GetMaxSpeed() * 2.0f;

            if (maxSpeed < PhysicsGlobals.Epsilon)
                maxSpeed = MaxInterpolatedVelocity;

            var delta = OriginalDistance - dist;

            ProgressQuantum += (float)quantum;
            FrameCounter++;

            if (FrameCounter < 5 || PhysicsObj.GetStickyObject() != 0 || delta >= PhysicsGlobals.Epsilon && delta / ProgressQuantum / maxSpeed >= 0.3f)
            {
                if (FrameCounter >= 5)
                {
                    FrameCounter = 0;
                    ProgressQuantum = 0.0f;
                    OriginalDistance = dist;
                }

                // retail: Position::subtract2. The node as the object sees it: where it lies and how it is turned.
                // (ACE.Server's physics subtracts the frames as Frame::subtract1 does, which is right only for an object that is not turned.)
                var target = first.Position;
                var position = PhysicsObj.Position;

                var offset = new WorldFrame(position.LocalToLocal(target, Vector3.Zero),
                    Quaternion.Normalize(Quaternion.Conjugate(position.Frame.Orientation) * target.Frame.Orientation));

                var maxQuantum = maxSpeed * quantum;
                var distance = offset.Origin.Length();

                if (distance <= 0.05f)
                    NodeCompleted(true);

                if (distance > maxQuantum)
                    offset.Origin *= (float)maxQuantum / distance;

                if (KeepHeading)
                    offset.SetHeading(0.0f);

                frame = offset;
                return;
            }

            // near enough counts as there
            if (dist < 0.2f)
            {
                NodeCompleted(true);
                return;
            }

            NodeFailCounter++;

            NodeCompleted(false);
        }
    }
}
