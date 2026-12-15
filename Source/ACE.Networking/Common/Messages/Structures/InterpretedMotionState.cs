using System;
using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What an object is doing, as everyone who sees it is told: its stance, how it moves forward, sideways and around, and the actions that it plays once.<para />
    /// Only what differs from standing still is sent. A value that is null is not sent,
    /// and the flags that tell the client which values follow are made from which of them are set.<para />
    /// retail: InterpretedMotionState::Pack, InterpretedMotionState::UnPack
    /// </summary>
    public readonly record struct InterpretedMotionState : IMessageStructure<InterpretedMotionState>
    {
        /// <summary>
        /// The most actions that the 5 bits of their count can say.
        /// </summary>
        public const int MaxCommands = 31;

        public static int MinSize => 4;

        public MotionStance? CurrentStyle { get; init; }

        public MotionCommand? ForwardCommand { get; init; }

        public MotionCommand? SidestepCommand { get; init; }

        public MotionCommand? TurnCommand { get; init; }

        public float? ForwardSpeed { get; init; }

        public float? SidestepSpeed { get; init; }

        public float? TurnSpeed { get; init; }

        /// <summary>
        /// The actions to play once, such as an attack or an emote.
        /// </summary>
        public IReadOnlyList<MotionItem> Commands { get; init; }

        /// <summary>
        /// Writes the state, and the padding after it.
        /// </summary>
        /// <exception cref="ArgumentException">There are more than 31 actions.</exception>
        public void Write(ref MessageWriter writer)
        {
            var count = Commands?.Count ?? 0;

            if (count > MaxCommands)
                throw new ArgumentException($"A motion state can have at most {MaxCommands} actions.");

            var flags = MovementStateFlag.Invalid;

            if (CurrentStyle != null)
                flags |= MovementStateFlag.CurrentStyle;

            if (ForwardCommand != null)
                flags |= MovementStateFlag.ForwardCommand;

            if (SidestepCommand != null)
                flags |= MovementStateFlag.SideStepCommand;

            if (TurnCommand != null)
                flags |= MovementStateFlag.TurnCommand;

            if (ForwardSpeed != null)
                flags |= MovementStateFlag.ForwardSpeed;

            if (SidestepSpeed != null)
                flags |= MovementStateFlag.SideStepSpeed;

            if (TurnSpeed != null)
                flags |= MovementStateFlag.TurnSpeed;

            // The flags are the low 7 bits, and the number of actions is above them
            writer.WriteUInt32((uint)flags | ((uint)count << 7));

            // The stance and the commands are sent as their low 16 bits
            if (CurrentStyle != null)
                writer.WriteUInt16((ushort)CurrentStyle.GetValueOrDefault());

            if (ForwardCommand != null)
                writer.WriteUInt16((ushort)ForwardCommand.GetValueOrDefault());

            if (SidestepCommand != null)
                writer.WriteUInt16((ushort)SidestepCommand.GetValueOrDefault());

            if (TurnCommand != null)
                writer.WriteUInt16((ushort)TurnCommand.GetValueOrDefault());

            if (ForwardSpeed != null)
                writer.WriteSingle(ForwardSpeed.GetValueOrDefault());

            if (SidestepSpeed != null)
                writer.WriteSingle(SidestepSpeed.GetValueOrDefault());

            if (TurnSpeed != null)
                writer.WriteSingle(TurnSpeed.GetValueOrDefault());

            for (var i = 0; i < count; i++)
                Commands[i].Write(ref writer);

            writer.Align();
        }

        public static InterpretedMotionState Read(ref MessageReader reader)
        {
            var packed = reader.ReadUInt32();
            var flags = (MovementStateFlag)(packed & 0x7F);
            var count = reader.CheckCount((packed >> 7) & MaxCommands, MotionItem.Size);

            var state = new InterpretedMotionState
            {
                CurrentStyle = (flags & MovementStateFlag.CurrentStyle) != 0 ? MotionItem.ReadStance(ref reader) : null,
                ForwardCommand = (flags & MovementStateFlag.ForwardCommand) != 0 ? MotionItem.ReadCommand(ref reader) : null,
                SidestepCommand = (flags & MovementStateFlag.SideStepCommand) != 0 ? MotionItem.ReadCommand(ref reader) : null,
                TurnCommand = (flags & MovementStateFlag.TurnCommand) != 0 ? MotionItem.ReadCommand(ref reader) : null,
                ForwardSpeed = (flags & MovementStateFlag.ForwardSpeed) != 0 ? reader.ReadSingle() : null,
                SidestepSpeed = (flags & MovementStateFlag.SideStepSpeed) != 0 ? reader.ReadSingle() : null,
                TurnSpeed = (flags & MovementStateFlag.TurnSpeed) != 0 ? reader.ReadSingle() : null,
                Commands = Array.Empty<MotionItem>(),
            };

            if (count != 0)
            {
                var commands = new MotionItem[count];

                for (var i = 0; i < commands.Length; i++)
                    commands[i] = MotionItem.Read(ref reader);

                state = state with { Commands = commands };
            }

            reader.Align();

            return state;
        }
    }
}
