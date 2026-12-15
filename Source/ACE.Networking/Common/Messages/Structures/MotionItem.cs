using System;
using System.Collections.Frozen;
using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// One action in an object's motion, such as an attack or an emote, played once on top of what the object is doing.
    /// </summary>
    /// <param name="Sequence">The number of the action among the object's actions, in 15 bits, so that one that was played already isn't played again.</param>
    /// <param name="IsAutonomous">Whether the object's own client started the action, and not the server.</param>
    public readonly record struct MotionItem(MotionCommand Command, ushort Sequence, bool IsAutonomous, float Speed) : IMessageStructure<MotionItem>
    {
        /// <summary>
        /// The command, the sequence and the speed.
        /// </summary>
        public const int Size = 8;

        public static int MinSize => Size;

        // A command is sent as its low 16 bits, which the client looks up in its table of them all
        private static readonly FrozenDictionary<ushort, MotionCommand> commands = BuildCommands();

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16((ushort)Command);
            writer.WriteUInt16((ushort)((Sequence & 0x7FFF) | (IsAutonomous ? 0x8000 : 0)));
            writer.WriteSingle(Speed);
        }

        public static MotionItem Read(ref MessageReader reader)
        {
            var command = ReadCommand(ref reader);
            var sequence = reader.ReadUInt16();
            var speed = reader.ReadSingle();

            return new MotionItem(command, (ushort)(sequence & 0x7FFF), (sequence & 0x8000) != 0, speed);
        }

        /// <summary>
        /// Reads a command that is sent as its low 16 bits. One that isn't known keeps the bits that were sent.
        /// </summary>
        public static MotionCommand ReadCommand(ref MessageReader reader)
        {
            var sent = reader.ReadUInt16();

            return commands.TryGetValue(sent, out var command) ? command : (MotionCommand)sent;
        }

        /// <summary>
        /// Reads a stance that is sent as its low 16 bits.
        /// </summary>
        public static MotionStance ReadStance(ref MessageReader reader)
        {
            var sent = reader.ReadUInt16();

            return sent == 0 ? MotionStance.Invalid : (MotionStance)(0x80000000 | sent);
        }

        private static FrozenDictionary<ushort, MotionCommand> BuildCommands()
        {
            var table = new Dictionary<ushort, MotionCommand>();

            foreach (var command in Enum.GetValues<MotionCommand>())
                table.TryAdd((ushort)command, command);

            return table.ToFrozenDictionary();
        }
    }
}
