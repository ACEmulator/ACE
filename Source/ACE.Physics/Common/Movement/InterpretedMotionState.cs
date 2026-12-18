using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The motions an object makes, worked out: a walk backwards is a walk forwards at a negative speed, a run is a run.
    /// This is what other clients are told.
    /// </summary>
    public sealed class InterpretedMotionState
    {
        public readonly List<ActionNode> Actions = new List<ActionNode>();

        public uint CurrentStyle = (uint)MotionCommand.NonCombat;
        public uint ForwardCommand = (uint)MotionCommand.Ready;
        public float ForwardSpeed = 1.0f;
        public uint SideStepCommand;
        public float SideStepSpeed = 1.0f;
        public uint TurnCommand;
        public float TurnSpeed = 1.0f;

        public void AddAction(uint action, float speed, int stamp, bool autonomous)
        {
            Actions.Add(new ActionNode(action, speed, stamp, autonomous));
        }

        public void ApplyMotion(uint motion, in MovementParameters movementParams)
        {
            switch (motion)
            {
                case (uint)MotionCommand.TurnRight:
                    TurnCommand = (uint)MotionCommand.TurnRight;
                    TurnSpeed = movementParams.Speed;
                    break;

                case (uint)MotionCommand.SideStepRight:
                    SideStepCommand = (uint)MotionCommand.SideStepRight;
                    SideStepSpeed = movementParams.Speed;
                    break;

                default:
                    if ((motion & (uint)CommandMask.SubState) != 0)
                    {
                        ForwardCommand = motion;
                        ForwardSpeed = movementParams.Speed;
                    }
                    else if ((motion & (uint)CommandMask.Style) != 0)
                    {
                        ForwardCommand = (uint)MotionCommand.Ready;
                        CurrentStyle = motion;
                    }
                    else if ((motion & (uint)CommandMask.Action) != 0)
                    {
                        AddAction(motion, movementParams.Speed, movementParams.ActionStamp, movementParams.Autonomous);
                    }
                    break;
            }
        }

        /// <summary>
        /// Takes over the style and the three motions. The actions stay as they are.
        /// </summary>
        public void CopyMovementFrom(InterpretedMotionState state)
        {
            CurrentStyle = state.CurrentStyle;
            ForwardCommand = state.ForwardCommand;
            ForwardSpeed = state.ForwardSpeed;
            SideStepCommand = state.SideStepCommand;
            SideStepSpeed = state.SideStepSpeed;
            TurnCommand = state.TurnCommand;
            TurnSpeed = state.TurnSpeed;
        }

        public int GetNumActions()
        {
            return Actions.Count;
        }

        /// <summary>
        /// Takes out the oldest action.
        /// </summary>
        /// <returns>The action, or 0 when there was none.</returns>
        public uint RemoveAction()
        {
            if (Actions.Count == 0)
                return 0;

            var action = Actions[0];

            Actions.RemoveAt(0);

            return action.Action;
        }

        public void RemoveMotion(uint motion)
        {
            switch (motion)
            {
                case (uint)MotionCommand.TurnRight:
                    TurnCommand = 0;
                    break;

                case (uint)MotionCommand.SideStepRight:
                    SideStepCommand = 0;
                    break;

                default:
                    if ((motion & (uint)CommandMask.SubState) != 0)
                    {
                        if (ForwardCommand == motion)
                        {
                            ForwardCommand = (uint)MotionCommand.Ready;
                            ForwardSpeed = 1.0f;
                        }
                    }
                    else if ((motion & (uint)CommandMask.Style) != 0)
                    {
                        if (CurrentStyle == motion)
                            CurrentStyle = (uint)MotionCommand.NonCombat;
                    }
                    break;
            }
        }

        /// <summary>
        /// Whether the object sidesteps or turns.
        /// </summary>
        public bool HasCommands()
        {
            return SideStepCommand != 0 || TurnCommand != 0;
        }
    }
}
