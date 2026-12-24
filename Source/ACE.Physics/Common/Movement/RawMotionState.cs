using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Physics.Common
{
    /// <summary>
    /// The motions an object was told to make, as its player asked for them: before running, walking backwards and the like are worked out.
    /// </summary>
    public sealed class RawMotionState
    {
        public readonly List<ActionNode> Actions = new List<ActionNode>();

        public HoldKey CurrentHoldKey = HoldKey.None;
        public uint CurrentStyle = (uint)MotionCommand.NonCombat;
        public uint ForwardCommand = (uint)MotionCommand.Ready;
        public HoldKey ForwardHoldKey = HoldKey.Invalid;
        public float ForwardSpeed = 1.0f;
        public uint SideStepCommand;
        public HoldKey SideStepHoldKey = HoldKey.Invalid;
        public float SideStepSpeed = 1.0f;
        public uint TurnCommand;
        public HoldKey TurnHoldKey = HoldKey.Invalid;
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
                case (uint)MotionCommand.TurnLeft:
                    TurnCommand = motion;
                    TurnHoldKey = movementParams.SetHoldKey ? HoldKey.Invalid : movementParams.HoldKeyToApply;
                    TurnSpeed = movementParams.Speed;
                    break;

                case (uint)MotionCommand.SideStepRight:
                case (uint)MotionCommand.SideStepLeft:
                    SideStepCommand = motion;
                    SideStepHoldKey = movementParams.SetHoldKey ? HoldKey.Invalid : movementParams.HoldKeyToApply;
                    SideStepSpeed = movementParams.Speed;
                    break;

                default:
                    if ((motion & (uint)CommandMask.SubState) != 0)
                    {
                        if (motion != (uint)MotionCommand.RunForward)
                        {
                            ForwardCommand = motion;
                            ForwardHoldKey = movementParams.SetHoldKey ? HoldKey.Invalid : movementParams.HoldKeyToApply;
                            ForwardSpeed = movementParams.Speed;
                        }
                    }
                    else if ((motion & (uint)CommandMask.Style) != 0)
                    {
                        if (CurrentStyle != motion)
                        {
                            ForwardCommand = (uint)MotionCommand.Ready;
                            CurrentStyle = motion;
                        }
                    }
                    else if ((motion & (uint)CommandMask.Action) != 0)
                    {
                        AddAction(motion, movementParams.Speed, movementParams.ActionStamp, movementParams.Autonomous);
                    }
                    break;
            }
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
                case (uint)MotionCommand.TurnLeft:
                    TurnCommand = 0;
                    break;

                case (uint)MotionCommand.SideStepRight:
                case (uint)MotionCommand.SideStepLeft:
                    SideStepCommand = 0;
                    break;

                default:
                    if ((motion & (uint)CommandMask.SubState) != 0)
                    {
                        if (motion == ForwardCommand)
                        {
                            ForwardCommand = (uint)MotionCommand.Ready;
                            ForwardSpeed = 1.0f;
                        }
                    }
                    else if ((motion & (uint)CommandMask.Style) != 0)
                    {
                        if (motion == CurrentStyle)
                            CurrentStyle = (uint)MotionCommand.NonCombat;
                    }
                    break;
            }
        }
    }
}
