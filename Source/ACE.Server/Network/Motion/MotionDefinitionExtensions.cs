using System.Numerics;

using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Network.Sequence;

using Library = ACE.Networking.Common.Messages.Structures;

namespace ACE.Server.Network.Structure
{
    /// <summary>
    /// A movement as its definition in ACE.Networking, which writes it. Each takes the next motion sequence for every action in it, so it is for one message.
    /// </summary>
    public static class MotionDefinitionExtensions
    {
        /// <summary>
        /// What a MovementData made from the motion sends, without making one.
        /// </summary>
        public static Library.MovementData ToDefinition(this Motion motion)
        {
            var data = NewMovementData(motion.MovementType, motion.MotionFlags, motion.Stance);

            switch (motion.MovementType)
            {
                case MovementType.Invalid:

                    // the motion has the stance, and its state none
                    var flags = motion.MotionState.BuildMovementFlags() & ~MovementStateFlag.CurrentStyle;

                    if (motion.Stance != 0 && motion.Stance != MotionStance.Invalid)
                        flags |= MovementStateFlag.CurrentStyle;

                    return data with
                    {
                        State = motion.MotionState.ToDefinition(motion.Stance, flags),
                        StickyObjectId = (motion.MotionFlags & MotionFlags.StickToObject) != 0 ? motion.TargetGuid.Full : null,
                    };

                case MovementType.MoveToObject:
                    return data.WithMove(motion.TargetGuid.Full, motion.Position.Cell, motion.Position.Pos, motion.MoveToParameters, motion.RunRate);

                case MovementType.MoveToPosition:
                    return data.WithMove(0, motion.Position.Cell, motion.Position.Pos, motion.MoveToParameters, motion.RunRate);

                case MovementType.TurnToObject:
                    return data.WithTurn(motion.TargetGuid.Full, motion.DesiredHeading, motion.MoveToParameters.MovementParameters, motion.MoveToParameters.Speed, motion.DesiredHeading);

                case MovementType.TurnToHeading:
                    return data.WithTurn(0, 0, motion.MoveToParameters.MovementParameters, motion.MoveToParameters.Speed, motion.DesiredHeading);
            }

            return data;
        }

        public static Library.MovementData ToDefinition(this MovementData movement)
        {
            var data = NewMovementData(movement.MovementType, movement.MotionFlags, movement.CurrentStyle);

            switch (movement.MovementType)
            {
                case MovementType.Invalid:

                    var state = movement.Invalid.State;

                    return data with
                    {
                        State = state.ToDefinition(state.CurrentStyle, state.Flags),
                        StickyObjectId = (movement.MotionFlags & MotionFlags.StickToObject) != 0 ? movement.Invalid.StickyObject.Full : null,
                    };

                case MovementType.MoveToObject:
                    var toObject = movement.MoveToObject;
                    return data.WithMove(toObject.Target.Full, toObject.Origin.CellID, toObject.Origin.Position, toObject.MoveToParams, toObject.RunRate);

                case MovementType.MoveToPosition:
                    var toPosition = movement.MoveToPosition;
                    return data.WithMove(0, toPosition.Origin.CellID, toPosition.Origin.Position, toPosition.MoveToParams, toPosition.RunRate);

                case MovementType.TurnToObject:
                    var turnTo = movement.TurnToObject;
                    return data.WithTurn(turnTo.Target.Full, turnTo.DesiredHeading, turnTo.TurnToParameters.MovementParams, turnTo.TurnToParameters.Speed, turnTo.TurnToParameters.DesiredHeading);

                case MovementType.TurnToHeading:
                    var turn = movement.TurnToHeading.TurnToParameters;
                    return data.WithTurn(0, 0, turn.MovementParams, turn.Speed, turn.DesiredHeading);
            }

            return data;
        }

        private static Library.MovementData NewMovementData(MovementType type, MotionFlags flags, MotionStance stance)
        {
            return new Library.MovementData
            {
                Type = type,
                StandingLongJump = (flags & MotionFlags.StandingLongJump) != 0,
                CurrentStyle = stance,
            };
        }

        /// <param name="flags">The parts to send.</param>
        private static Library.InterpretedMotionState ToDefinition(this InterpretedMotionState state, MotionStance stance, MovementStateFlag flags)
        {
            return new Library.InterpretedMotionState
            {
                CurrentStyle = (flags & MovementStateFlag.CurrentStyle) != 0 ? stance : null,
                ForwardCommand = (flags & MovementStateFlag.ForwardCommand) != 0 ? state.ForwardCommand : null,
                SidestepCommand = (flags & MovementStateFlag.SideStepCommand) != 0 ? state.SidestepCommand : null,
                TurnCommand = (flags & MovementStateFlag.TurnCommand) != 0 ? state.TurnCommand : null,
                ForwardSpeed = (flags & MovementStateFlag.ForwardSpeed) != 0 ? state.ForwardSpeed : null,
                SidestepSpeed = (flags & MovementStateFlag.SideStepSpeed) != 0 ? state.SidestepSpeed : null,
                TurnSpeed = (flags & MovementStateFlag.TurnSpeed) != 0 ? state.TurnSpeed : null,
                Commands = NextActions(state),
            };
        }

        private static Library.MotionItem[] NextActions(InterpretedMotionState state)
        {
            if (state.Commands == null || state.Commands.Count == 0)
                return null;

            var actions = new Library.MotionItem[state.Commands.Count];

            for (var i = 0; i < actions.Length; i++)
            {
                var command = state.Commands[i];

                actions[i] = new Library.MotionItem(command.MotionCommand, command.WorldObject.Sequences.GetNextSequenceValue(SequenceType.Motion), command.IsAutonomous, command.Speed);
            }

            return actions;
        }

        private static Library.MovementData WithMove(this in Library.MovementData data, uint targetId, uint cell, Vector3 origin, MoveToParameters parameters, float runRate)
        {
            return data with
            {
                TargetId = targetId,
                TargetCell = cell,
                TargetOrigin = origin,
                Parameters = parameters.MovementParameters,
                DistanceToObject = parameters.DistanceToObject,
                MinDistance = parameters.MinDistance,
                FailDistance = parameters.FailDistance,
                Speed = parameters.Speed,
                WalkRunThreshold = parameters.WalkRunThreshold,
                DesiredHeading = parameters.DesiredHeading,
                RunRate = runRate,
            };
        }

        private static Library.MovementData WithTurn(this in Library.MovementData data, uint targetId, float targetHeading, MovementParams parameters, float speed, float desiredHeading)
        {
            return data with
            {
                TargetId = targetId,
                TargetHeading = targetHeading,
                Parameters = parameters,
                Speed = speed,
                DesiredHeading = desiredHeading,
            };
        }
    }
}
