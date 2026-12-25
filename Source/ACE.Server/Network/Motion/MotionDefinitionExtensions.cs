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
        /// What a motion that the server gives an object sends.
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

        /// <summary>
        /// What a player's own movement sends, which is always a state.
        /// </summary>
        public static Library.MovementData ToDefinition(this MovementData movement)
        {
            var state = movement.Invalid.State;

            return NewMovementData(MovementType.Invalid, movement.MotionFlags, movement.CurrentStyle) with
            {
                State = state.ToDefinition(state.CurrentStyle, state.Flags),
                StickyObjectId = (movement.MotionFlags & MotionFlags.StickToObject) != 0 ? movement.Invalid.StickyObject.Full : null,
            };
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
