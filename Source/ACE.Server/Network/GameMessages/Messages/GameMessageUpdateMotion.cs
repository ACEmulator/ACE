using System.IO;

using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using ACE.Server.Network.Structure;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdateMotion : GameMessage
    {
        public GameMessageUpdateMotion(WorldObject wo, MovementData movementData)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, Build(wo, movementData))
        {
        }

        public GameMessageUpdateMotion(WorldObject wo, Motion motion)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, Build(wo, new MovementData(wo, motion)))
        {
        }

        public void Send(WorldObject wo, MovementData movementData)
        {
            Write(Writer, wo, movementData);
        }

        private static byte[] Build(WorldObject wo, MovementData movementData)
        {
            var writer = StartBuild(GameMessageOpcode.Motion);

            Write(writer, wo, movementData);

            return FinishBuild(writer);
        }

        private static void Write(BinaryWriter writer, WorldObject wo, MovementData movementData)
        {
            writer.WriteGuid(wo.Guid);
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
            writer.Write(movementData);
        }

        public static bool IsPlayerLocomotion(MovementData data)
        {
            var state = data.Invalid?.State;
            return data.IsAutonomous && data.MovementType == MovementType.Invalid &&
                data.MotionFlags == MotionFlags.None && state != null && !(state.Commands?.Count > 0) &&
                state.ForwardCommand is MotionCommand.Invalid or MotionCommand.Ready or MotionCommand.WalkForward
                    or MotionCommand.WalkBackwards or MotionCommand.RunForward &&
                state.TurnCommand is MotionCommand.Invalid or MotionCommand.TurnRight or MotionCommand.TurnLeft &&
                state.SidestepCommand is MotionCommand.Invalid or MotionCommand.SideStepRight or MotionCommand.SideStepLeft;
        }

        // Retail observers receive the NonCombat stance only in the outer header.
        // Reuse the published GUID and sequences without touching the source data.
        public GameMessage ForPlayerObserver(MovementData data, MotionStance stance)
        {
            // MoveToState may omit an unchanged style. Preserve the outer stance
            // and keep the inner style for combat, as in the retail messages.
            var style = data.CurrentStyle == 0 ? stance : data.CurrentStyle;
            if (!IsPlayerLocomotion(data) || style == 0 || style == MotionStance.Invalid ||
                (style != MotionStance.NonCombat && data.CurrentStyle == style))
                return this;

            return new ObserverMotion(this, data, style);
        }

        private sealed class ObserverMotion : GameMessage
        {
            public ObserverMotion(GameMessage original, MovementData data, MotionStance style)
                : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, (int)original.Data.Length)
            {
                const int bodyOffset = 16;
                Writer.Write(original.Data.GetBuffer(), sizeof(uint), bodyOffset - sizeof(uint));
                Writer.Write((byte)data.MovementType);
                Writer.Write((byte)data.MotionFlags);
                Writer.Write((ushort)style);
                var state = new InterpretedMotionState(data.Invalid.State) { CurrentStyle = style };
                if (style == MotionStance.NonCombat)
                    state.Flags &= ~MovementStateFlag.CurrentStyle;
                else
                    state.Flags |= MovementStateFlag.CurrentStyle;
                Writer.Write(state);
            }
        }
    }
}
