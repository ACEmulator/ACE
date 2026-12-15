using ACE.Entity;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// What the player's character is doing and where it is, by its client: sent whenever the keys that are held change.<para />
    /// The sequences tell the server which of its own changes the client had seen when it sent this, so that the server can drop a report that is out of date.<para />
    /// retail: CommandInterpreter::SendMovementEvent, MoveToStatePack::Pack
    /// </summary>
    /// <param name="InstanceSequence">The number of the life of the character's object, as the client knows it.</param>
    /// <param name="ServerControlSequence">The number of the last move that the server made for the character, as the client knows it.</param>
    /// <param name="TeleportSequence">The number of the character's last teleport, as the client knows it.</param>
    /// <param name="ForcePositionSequence">The number of the last time that the server put the character where it wanted it, as the client knows it.</param>
    /// <param name="Contact">Whether the character is standing on something.</param>
    /// <param name="StandingLongJump">Whether the character is gathering itself for a jump from a standstill.</param>
    public readonly record struct GameActionMoveToState(
        RawMotionState State,
        WorldPosition Position,
        ushort InstanceSequence,
        ushort ServerControlSequence,
        ushort TeleportSequence,
        ushort ForcePositionSequence,
        bool Contact,
        bool StandingLongJump) : IGameAction<GameActionMoveToState>
    {
        public static GameActionType ActionType => GameActionType.MoveToState;

        public void Write(ref MessageWriter writer)
        {
            State.Write(ref writer);

            writer.WritePosition(Position);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(ServerControlSequence);
            writer.WriteUInt16(TeleportSequence);
            writer.WriteUInt16(ForcePositionSequence);
            writer.WriteByte((byte)((Contact ? 1 : 0) | (StandingLongJump ? 2 : 0)));
            writer.Align();
        }

        public static bool TryRead(ref MessageReader reader, out GameActionMoveToState message)
        {
            var state = RawMotionState.Read(ref reader);
            var position = reader.ReadPosition();
            var instanceSequence = reader.ReadUInt16();
            var serverControlSequence = reader.ReadUInt16();
            var teleportSequence = reader.ReadUInt16();
            var forcePositionSequence = reader.ReadUInt16();
            var contact = reader.ReadByte();

            reader.Align();

            message = new GameActionMoveToState(state, position, instanceSequence, serverControlSequence, teleportSequence, forcePositionSequence, (contact & 1) != 0, (contact & 2) != 0);

            return !reader.Failed;
        }
    }
}
