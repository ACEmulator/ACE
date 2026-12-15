using System;
using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What a player's client has its character doing: the keys that are held, as commands, and the stance.<para />
    /// Only what differs from standing still is sent. A value that is null is not sent,
    /// and the flags that tell the server which values follow are made from which of them are set.<para />
    /// retail: RawMotionState::Pack, RawMotionState::UnPack
    /// </summary>
    public readonly record struct RawMotionState : IMessageStructure<RawMotionState>
    {
        public static int MinSize => 4;

        /// <summary>
        /// Whether the character walks or runs.
        /// </summary>
        public HoldKey? CurrentHoldKey { get; init; }

        public MotionStance? CurrentStyle { get; init; }

        public MotionCommand? ForwardCommand { get; init; }

        public HoldKey? ForwardHoldKey { get; init; }

        public float? ForwardSpeed { get; init; }

        public MotionCommand? SidestepCommand { get; init; }

        public HoldKey? SidestepHoldKey { get; init; }

        public float? SidestepSpeed { get; init; }

        public MotionCommand? TurnCommand { get; init; }

        public HoldKey? TurnHoldKey { get; init; }

        public float? TurnSpeed { get; init; }

        /// <summary>
        /// The actions to play once, such as emotes.
        /// </summary>
        public IReadOnlyList<MotionItem> Commands { get; init; }

        /// <summary>
        /// Whether a key that moves the character is held.
        /// </summary>
        public bool HasMovement => ForwardCommand != null || SidestepCommand != null || TurnCommand != null;

        public void Write(ref MessageWriter writer)
        {
            var flags = RawMotionFlags.Invalid;

            if (CurrentHoldKey != null)
                flags |= RawMotionFlags.CurrentHoldKey;

            if (CurrentStyle != null)
                flags |= RawMotionFlags.CurrentStyle;

            if (ForwardCommand != null)
                flags |= RawMotionFlags.ForwardCommand;

            if (ForwardHoldKey != null)
                flags |= RawMotionFlags.ForwardHoldKey;

            if (ForwardSpeed != null)
                flags |= RawMotionFlags.ForwardSpeed;

            if (SidestepCommand != null)
                flags |= RawMotionFlags.SideStepCommand;

            if (SidestepHoldKey != null)
                flags |= RawMotionFlags.SideStepHoldKey;

            if (SidestepSpeed != null)
                flags |= RawMotionFlags.SideStepSpeed;

            if (TurnCommand != null)
                flags |= RawMotionFlags.TurnCommand;

            if (TurnHoldKey != null)
                flags |= RawMotionFlags.TurnHoldKey;

            if (TurnSpeed != null)
                flags |= RawMotionFlags.TurnSpeed;

            var count = Commands?.Count ?? 0;

            // The flags are the low 11 bits, and the number of actions is above them
            writer.WriteUInt32((uint)flags | ((uint)count << 11));

            if (CurrentHoldKey != null)
                writer.WriteUInt32((uint)CurrentHoldKey.GetValueOrDefault());

            if (CurrentStyle != null)
                writer.WriteUInt32((uint)CurrentStyle.GetValueOrDefault());

            if (ForwardCommand != null)
                writer.WriteUInt32((uint)ForwardCommand.GetValueOrDefault());

            if (ForwardHoldKey != null)
                writer.WriteUInt32((uint)ForwardHoldKey.GetValueOrDefault());

            if (ForwardSpeed != null)
                writer.WriteSingle(ForwardSpeed.GetValueOrDefault());

            if (SidestepCommand != null)
                writer.WriteUInt32((uint)SidestepCommand.GetValueOrDefault());

            if (SidestepHoldKey != null)
                writer.WriteUInt32((uint)SidestepHoldKey.GetValueOrDefault());

            if (SidestepSpeed != null)
                writer.WriteSingle(SidestepSpeed.GetValueOrDefault());

            if (TurnCommand != null)
                writer.WriteUInt32((uint)TurnCommand.GetValueOrDefault());

            if (TurnHoldKey != null)
                writer.WriteUInt32((uint)TurnHoldKey.GetValueOrDefault());

            if (TurnSpeed != null)
                writer.WriteSingle(TurnSpeed.GetValueOrDefault());

            for (var i = 0; i < count; i++)
                Commands[i].Write(ref writer);
        }

        public static RawMotionState Read(ref MessageReader reader)
        {
            var packed = reader.ReadUInt32();
            var flags = (RawMotionFlags)(packed & 0x7FF);
            var count = reader.CheckCount(packed >> 11, MotionItem.Size);

            var state = new RawMotionState
            {
                CurrentHoldKey = (flags & RawMotionFlags.CurrentHoldKey) != 0 ? (HoldKey)reader.ReadUInt32() : null,
                CurrentStyle = (flags & RawMotionFlags.CurrentStyle) != 0 ? (MotionStance)reader.ReadUInt32() : null,
                ForwardCommand = (flags & RawMotionFlags.ForwardCommand) != 0 ? (MotionCommand)reader.ReadUInt32() : null,
                ForwardHoldKey = (flags & RawMotionFlags.ForwardHoldKey) != 0 ? (HoldKey)reader.ReadUInt32() : null,
                ForwardSpeed = (flags & RawMotionFlags.ForwardSpeed) != 0 ? reader.ReadSingle() : null,
                SidestepCommand = (flags & RawMotionFlags.SideStepCommand) != 0 ? (MotionCommand)reader.ReadUInt32() : null,
                SidestepHoldKey = (flags & RawMotionFlags.SideStepHoldKey) != 0 ? (HoldKey)reader.ReadUInt32() : null,
                SidestepSpeed = (flags & RawMotionFlags.SideStepSpeed) != 0 ? reader.ReadSingle() : null,
                TurnCommand = (flags & RawMotionFlags.TurnCommand) != 0 ? (MotionCommand)reader.ReadUInt32() : null,
                TurnHoldKey = (flags & RawMotionFlags.TurnHoldKey) != 0 ? (HoldKey)reader.ReadUInt32() : null,
                TurnSpeed = (flags & RawMotionFlags.TurnSpeed) != 0 ? reader.ReadSingle() : null,
                Commands = Array.Empty<MotionItem>(),
            };

            if (count == 0)
                return state;

            var commands = new MotionItem[count];

            for (var i = 0; i < commands.Length; i++)
                commands[i] = MotionItem.Read(ref reader);

            return state with { Commands = commands };
        }
    }
}
