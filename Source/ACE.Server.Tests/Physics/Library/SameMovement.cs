using System.Collections.Generic;
using System.Linq;

using ACE.Physics.Common;

using OldMovementParameters = global::ACE.Server.Physics.Animation.MovementParameters;
using OldPhysicsObj = global::ACE.Server.Physics.PhysicsObj;
using PhysicsObj = global::ACE.Physics.Common.PhysicsObj;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// Compares what an object of ACE.Server's physics and one of the library are doing: their motions, their moves to places and objects,
    /// what they are stuck to, what they watch and who watches them, and the animations they play.
    /// </summary>
    internal static class SameMovement
    {
        public static void Assert(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected.IsAnimating, actual.IsAnimating, what + " is animating");
            SameBits.Assert(expected.LastMoveWasAutonomous, actual.LastMoveWasAutonomous, what + " last move was autonomous");

            AssertAnimations(expected, actual, what);
            AssertMotions(expected, actual, what);
            AssertMoveTo(expected, actual, what);
            AssertSticky(expected, actual, what);
            AssertTargets(expected, actual, what);
        }

        private static void AssertAnimations(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected.PartArray == null, actual.PartArray == null, what + " has no parts");

            if (actual.PartArray == null)
                return;

            var oldSequence = expected.PartArray.Sequence;
            var sequence = actual.PartArray.Sequence;

            SameBits.Assert(oldSequence.AnimList.Count, sequence.AnimList.Count, what + " animations in the sequence");
            SameBits.Assert(IndexOf(oldSequence.AnimList, oldSequence.CurrAnim), IndexOf(sequence.AnimList, sequence.CurrAnim), what + " current animation");
            SameBits.Assert(IndexOf(oldSequence.AnimList, oldSequence.FirstCyclic), IndexOf(sequence.AnimList, sequence.FirstCyclic), what + " first cyclic animation");
            SameBits.Assert(oldSequence.FrameNumber, sequence.FrameNumber, what + " frame number");
            SameBits.Assert(oldSequence.Velocity, sequence.Velocity, what + " sequence velocity");
            SameBits.Assert(oldSequence.Omega, sequence.Omega, what + " sequence omega");

            var oldNode = oldSequence.AnimList.First;
            var node = sequence.AnimList.First;

            for (var i = 0; node != null; i++, oldNode = oldNode.Next, node = node.Next)
            {
                SameBits.Assert(oldNode.Value.Framerate, node.Value.Framerate, $"{what} animation {i} framerate");
                SameBits.Assert(oldNode.Value.LowFrame, node.Value.LowFrame, $"{what} animation {i} low frame");
                SameBits.Assert(oldNode.Value.HighFrame, node.Value.HighFrame, $"{what} animation {i} high frame");
            }

            var oldManager = expected.PartArray.MotionTableManager;
            var manager = actual.PartArray.MotionTableManager;

            SameBits.Assert(oldManager == null, manager == null, what + " has no motion table");

            if (manager == null)
                return;

            SameBits.Assert(oldManager.State.Style, manager.State.Style, what + " style");
            SameBits.Assert(oldManager.State.Substate, manager.State.Substate, what + " substate");
            SameBits.Assert(oldManager.State.SubstateMod, manager.State.SubstateMod, what + " substate speed");
            SameBits.Assert(oldManager.AnimationCounter, manager.AnimationCounter, what + " animation counter");

            SameBits.Assert(
                string.Join(" ", oldManager.State.Modifiers.Select(m => $"{m.ID:X8}@{System.BitConverter.SingleToUInt32Bits(m.SpeedMod):X8}")),
                string.Join(" ", manager.State.Modifiers.Select(m => $"{m.Id:X8}@{System.BitConverter.SingleToUInt32Bits(m.SpeedMod):X8}")),
                what + " modifiers");

            SameBits.Assert(
                string.Join(" ", oldManager.State.Actions.Select(m => $"{m.ID:X8}@{System.BitConverter.SingleToUInt32Bits(m.SpeedMod):X8}")),
                string.Join(" ", manager.State.Actions.Select(m => $"{m.Id:X8}@{System.BitConverter.SingleToUInt32Bits(m.SpeedMod):X8}")),
                what + " actions of the motion table");

            SameBits.Assert(
                string.Join(" ", oldManager.PendingAnimations.Select(a => $"{a.Motion:X8}x{a.NumAnims}")),
                string.Join(" ", manager.PendingAnimations.Select(a => $"{a.Motion:X8}x{a.NumAnims}")),
                what + " pending animations");
        }

        private static void AssertMotions(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected.MovementManager == null, actual.MovementManager == null, what + " has no movement manager");

            if (actual.MovementManager == null)
                return;

            var oldInterp = expected.MovementManager.MotionInterpreter;
            var interp = actual.MovementManager.MotionInterpreter;

            SameBits.Assert(oldInterp.Initted, interp.Initted, what + " interpreter initted");
            SameBits.Assert(oldInterp.StandingLongJump, interp.StandingLongJump, what + " standing long jump");
            SameBits.Assert(oldInterp.JumpExtent, interp.JumpExtent, what + " jump extent");
            SameBits.Assert(oldInterp.MyRunRate, interp.MyRunRate, what + " run rate");
            SameBits.Assert(oldInterp.CurrentSpeedFactor, interp.CurrentSpeedFactor, what + " speed factor");
            SameBits.Assert(oldInterp.ServerActionStamp, interp.ServerActionStamp, what + " action stamp");

            var oldRaw = oldInterp.RawState;
            var raw = interp.RawState;

            SameBits.Assert((uint)oldRaw.CurrentHoldKey, (uint)raw.CurrentHoldKey, what + " raw hold key");
            SameBits.Assert(oldRaw.CurrentStyle, raw.CurrentStyle, what + " raw style");
            SameBits.Assert(oldRaw.ForwardCommand, raw.ForwardCommand, what + " raw forward command");
            SameBits.Assert((uint)oldRaw.ForwardHoldKey, (uint)raw.ForwardHoldKey, what + " raw forward hold key");
            SameBits.Assert(oldRaw.ForwardSpeed, raw.ForwardSpeed, what + " raw forward speed");
            SameBits.Assert(oldRaw.SideStepCommand, raw.SideStepCommand, what + " raw sidestep command");
            SameBits.Assert((uint)oldRaw.SideStepHoldKey, (uint)raw.SideStepHoldKey, what + " raw sidestep hold key");
            SameBits.Assert(oldRaw.SideStepSpeed, raw.SideStepSpeed, what + " raw sidestep speed");
            SameBits.Assert(oldRaw.TurnCommand, raw.TurnCommand, what + " raw turn command");
            SameBits.Assert((uint)oldRaw.TurnHoldKey, (uint)raw.TurnHoldKey, what + " raw turn hold key");
            SameBits.Assert(oldRaw.TurnSpeed, raw.TurnSpeed, what + " raw turn speed");

            SameBits.Assert(
                string.Join(" ", oldRaw.Actions.Select(a => $"{a.Action:X8}@{System.BitConverter.SingleToUInt32Bits(a.Speed):X8}/{a.Stamp}/{a.Autonomous}")),
                string.Join(" ", raw.Actions.Select(a => $"{a.Action:X8}@{System.BitConverter.SingleToUInt32Bits(a.Speed):X8}/{a.Stamp}/{a.Autonomous}")),
                what + " raw actions");

            var oldState = oldInterp.InterpretedState;
            var state = interp.InterpretedState;

            SameBits.Assert(oldState.CurrentStyle, state.CurrentStyle, what + " style of the motion state");
            SameBits.Assert(oldState.ForwardCommand, state.ForwardCommand, what + " forward command");
            SameBits.Assert(oldState.ForwardSpeed, state.ForwardSpeed, what + " forward speed");
            SameBits.Assert(oldState.SideStepCommand, state.SideStepCommand, what + " sidestep command");
            SameBits.Assert(oldState.SideStepSpeed, state.SideStepSpeed, what + " sidestep speed");
            SameBits.Assert(oldState.TurnCommand, state.TurnCommand, what + " turn command");
            SameBits.Assert(oldState.TurnSpeed, state.TurnSpeed, what + " turn speed");

            SameBits.Assert(
                string.Join(" ", oldState.Actions.Select(a => $"{a.Action:X8}@{System.BitConverter.SingleToUInt32Bits(a.Speed):X8}/{a.Stamp}/{a.Autonomous}")),
                string.Join(" ", state.Actions.Select(a => $"{a.Action:X8}@{System.BitConverter.SingleToUInt32Bits(a.Speed):X8}/{a.Stamp}/{a.Autonomous}")),
                what + " actions");

            SameBits.Assert(
                string.Join(" ", oldInterp.PendingMotions.Select(m => $"{m.ContextID}/{m.Motion:X8}/{(uint)m.JumpErrorCode:X}")),
                string.Join(" ", interp.PendingMotions.Select(m => $"{m.ContextId}/{m.Motion:X8}/{(uint)m.JumpErrorCode:X}")),
                what + " pending motions");
        }

        private static void AssertMoveTo(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            if (actual.MovementManager == null)
                return;

            var oldMoveTo = expected.MovementManager.MoveToManager;
            var moveTo = actual.MovementManager.MoveToManager;

            SameBits.Assert((uint)oldMoveTo.MovementType, (uint)moveTo.MovementType, what + " kind of move");
            SameBits.Assert(oldMoveTo.SoughtPosition, moveTo.SoughtPosition, what + " sought position");
            SameBits.Assert(oldMoveTo.CurrentTargetPosition, moveTo.CurrentTargetPosition, what + " target position");

            // the server's is not there until the first move
            if (oldMoveTo.StartingPosition != null)
                SameBits.Assert(oldMoveTo.StartingPosition, moveTo.StartingPosition, what + " starting position");

            Assert(oldMoveTo.MovementParams, moveTo.MovementParams, what + " parameters of the move");

            SameBits.Assert(oldMoveTo.PreviousHeading, moveTo.PreviousHeading, what + " previous heading");
            SameBits.Assert(oldMoveTo.PreviousDistance, moveTo.PreviousDistance, what + " previous distance");
            SameBits.Assert(oldMoveTo.PreviousDistanceTime, moveTo.PreviousDistanceTime, what + " previous distance time");
            SameBits.Assert(oldMoveTo.OriginalDistance, moveTo.OriginalDistance, what + " original distance");
            SameBits.Assert(oldMoveTo.OriginalDistanceTime, moveTo.OriginalDistanceTime, what + " original distance time");
            SameBits.Assert(oldMoveTo.FailProgressCount, moveTo.FailProgressCount, what + " fail progress count");
            SameBits.Assert(oldMoveTo.SoughtObjectID, moveTo.SoughtObjectId, what + " sought object");
            SameBits.Assert(oldMoveTo.TopLevelObjectID, moveTo.TopLevelObjectId, what + " top level object");
            SameBits.Assert(oldMoveTo.SoughtObjectRadius, moveTo.SoughtObjectRadius, what + " sought object radius");
            SameBits.Assert(oldMoveTo.SoughtObjectHeight, moveTo.SoughtObjectHeight, what + " sought object height");
            SameBits.Assert(oldMoveTo.CurrentCommand, moveTo.CurrentCommand, what + " current command");
            SameBits.Assert(oldMoveTo.AuxCommand, moveTo.AuxCommand, what + " aux command");
            SameBits.Assert(oldMoveTo.MovingAway, moveTo.MovingAway, what + " moving away");
            SameBits.Assert(oldMoveTo.Initialized, moveTo.Initialized, what + " move initialized");
            SameBits.Assert(oldMoveTo.AlwaysTurn, moveTo.AlwaysTurn, what + " always turn");

            SameBits.Assert(
                string.Join(" ", oldMoveTo.PendingActions.Select(a => $"{(uint)a.Type}@{System.BitConverter.SingleToUInt32Bits(a.Heading):X8}")),
                string.Join(" ", moveTo.PendingActions.Select(a => $"{(uint)a.Type}@{System.BitConverter.SingleToUInt32Bits(a.Heading):X8}")),
                what + " steps of the move");
        }

        public static void Assert(OldMovementParameters expected, MovementParameters actual, string what)
        {
            SameBits.Assert((uint)expected.Flags, (uint)actual.Flags, what + " flags");
            SameBits.Assert(expected.DistanceToObject, actual.DistanceToObject, what + " distance to object");
            SameBits.Assert(expected.MinDistance, actual.MinDistance, what + " min distance");
            SameBits.Assert(expected.DesiredHeading, actual.DesiredHeading, what + " desired heading");
            SameBits.Assert(expected.Speed, actual.Speed, what + " speed");
            SameBits.Assert(expected.FailDistance, actual.FailDistance, what + " fail distance");
            SameBits.Assert(expected.WalkRunThreshold, actual.WalkRunThreshold, what + " walk run threshold");
            SameBits.Assert(expected.ContextID, actual.ContextId, what + " context");
            SameBits.Assert((uint)expected.HoldKeyToApply, (uint)actual.HoldKeyToApply, what + " hold key");
            SameBits.Assert(expected.ActionStamp, actual.ActionStamp, what + " action stamp");
        }

        private static void AssertSticky(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected.PositionManager == null, actual.PositionManager == null, what + " has no position manager");

            if (actual.PositionManager == null)
                return;

            var oldConstraint = expected.PositionManager.ConstraintManager;
            var constraint = actual.PositionManager.ConstraintManager;

            SameBits.Assert(oldConstraint == null, constraint == null, what + " has no constraint manager");

            if (constraint != null)
            {
                SameBits.Assert(oldConstraint.IsConstrained, constraint.IsConstrained, what + " is constrained");
                SameBits.Assert(oldConstraint.ConstraintPosOffset, constraint.ConstraintPosOffset, what + " constraint offset");
                SameBits.Assert(oldConstraint.ConstraintDistanceStart, constraint.ConstraintDistanceStart, what + " constraint start distance");
                SameBits.Assert(oldConstraint.ConstraintDistanceMax, constraint.ConstraintDistanceMax, what + " constraint max distance");

                if (oldConstraint.ConstraintPos != null)
                    SameBits.Assert(oldConstraint.ConstraintPos, constraint.ConstraintPos, what + " constraint position");
            }

            SameBits.Assert(expected.PositionManager.InterpolationManager == null, actual.PositionManager.InterpolationManager == null, what + " has no interpolation manager");

            var oldSticky = expected.PositionManager.StickyManager;
            var sticky = actual.PositionManager.StickyManager;

            SameBits.Assert(oldSticky == null, sticky == null, what + " has no sticky manager");

            if (sticky == null)
                return;

            SameBits.Assert(oldSticky.TargetID, sticky.TargetId, what + " stuck to");
            SameBits.Assert(oldSticky.TargetRadius, sticky.TargetRadius, what + " sticky radius");
            SameBits.Assert(oldSticky.Initialized, sticky.Initialized, what + " sticky initialized");
            SameBits.Assert(oldSticky.StickyTimeoutTime, sticky.StickyTimeoutTime, what + " sticky timeout");

            if (oldSticky.TargetPosition != null)
                SameBits.Assert(oldSticky.TargetPosition, sticky.TargetPosition, what + " sticky target position");
        }

        private static void AssertTargets(OldPhysicsObj expected, PhysicsObj actual, string what)
        {
            SameBits.Assert(expected.TargetManager == null, actual.TargetManager == null, what + " has no target manager");

            if (actual.TargetManager == null)
                return;

            var oldManager = expected.TargetManager;
            var manager = actual.TargetManager;

            SameBits.Assert(oldManager.LastUpdateTime, manager.LastUpdateTime, what + " targets last update");
            SameBits.Assert(oldManager.TargetInfo == null, manager.TargetInfo == null, what + " watches nothing");

            if (manager.TargetInfo != null)
            {
                var oldInfo = oldManager.TargetInfo;
                var info = manager.TargetInfo;

                SameBits.Assert(oldInfo.ContextID, info.ContextId, what + " target context");
                SameBits.Assert(oldInfo.ObjectID, info.ObjectId, what + " target");
                SameBits.Assert(oldInfo.Radius, info.Radius, what + " target radius");
                SameBits.Assert(oldInfo.Quantum, info.Quantum, what + " target quantum");
                SameBits.Assert((uint)oldInfo.Status, (uint)info.Status, what + " target status");
                SameBits.Assert(oldInfo.LastUpdateTime, info.LastUpdateTime, what + " target last update");
                SameBits.Assert(oldInfo.InterpolatedHeading, info.InterpolatedHeading, what + " target heading");
                SameBits.Assert(oldInfo.Velocity, info.Velocity, what + " target velocity");

                // the server's are not there until the target has told where it is
                if (oldInfo.TargetPosition != null)
                    SameBits.Assert(oldInfo.TargetPosition, info.TargetPosition, what + " target position told");

                if (oldInfo.InterpolatedPosition != null)
                    SameBits.Assert(oldInfo.InterpolatedPosition, info.InterpolatedPosition, what + " target position ahead");
            }

            var oldCount = oldManager.VoyeurTable == null ? 0 : oldManager.VoyeurTable.Count;
            var count = manager.VoyeurTable == null ? 0 : manager.VoyeurTable.Count;

            SameBits.Assert(oldCount, count, what + " watchers");

            if (count == 0)
                return;

            var oldVoyeurs = oldManager.VoyeurTable.Values.ToList();
            var voyeurs = manager.VoyeurTable.Values.ToList();

            for (var i = 0; i < count; i++)
            {
                SameBits.Assert(oldVoyeurs[i].ObjectID, voyeurs[i].ObjectId, $"{what} watcher {i}");
                SameBits.Assert(oldVoyeurs[i].Radius, voyeurs[i].Radius, $"{what} watcher {i} radius");
                SameBits.Assert(oldVoyeurs[i].Quantum, voyeurs[i].Quantum, $"{what} watcher {i} quantum");
                SameBits.Assert(oldVoyeurs[i].LastSentPosition, voyeurs[i].LastSentPosition, $"{what} watcher {i} last told position");
            }
        }

        private static int IndexOf<T>(LinkedList<T> list, LinkedListNode<T> node)
        {
            if (node == null)
                return -1;

            var index = 0;

            for (var current = list.First; current != null; current = current.Next, index++)
            {
                if (current == node)
                    return index;
            }

            return -2;
        }
    }
}
