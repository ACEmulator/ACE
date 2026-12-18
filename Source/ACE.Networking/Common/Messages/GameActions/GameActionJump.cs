using System.Numerics;

using ACE.Entity;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The player's character jumps.<para />
    /// retail: JumpPack::Pack
    /// </summary>
    /// <param name="Extent">How hard, from 0 to 1.</param>
    /// <param name="Velocity">In metres a second, in the character's own frame.</param>
    /// <param name="Position">Where the character jumps from.</param>
    /// <param name="InstanceSequence">The number of the life of the character's object, as the client knows it.</param>
    /// <param name="ServerControlSequence">The number of the last move that the server made for the character, as the client knows it.</param>
    /// <param name="TeleportSequence">The number of the character's last teleport, as the client knows it.</param>
    /// <param name="ForcePositionSequence">The number of the last time that the server put the character where it wanted it, as the client knows it.</param>
    public readonly record struct GameActionJump(
        float Extent,
        Vector3 Velocity,
        WorldPosition Position,
        ushort InstanceSequence,
        ushort ServerControlSequence,
        ushort TeleportSequence,
        ushort ForcePositionSequence) : IGameAction<GameActionJump>
    {
        public static GameActionType ActionType => GameActionType.Jump;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteSingle(Extent);
            writer.WriteVector3(Velocity);
            writer.WritePosition(Position);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(ServerControlSequence);
            writer.WriteUInt16(TeleportSequence);
            writer.WriteUInt16(ForcePositionSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionJump message)
        {
            var extent = reader.ReadSingle();
            var velocity = reader.ReadVector3();
            var position = reader.ReadPosition();
            var instanceSequence = reader.ReadUInt16();
            var serverControlSequence = reader.ReadUInt16();
            var teleportSequence = reader.ReadUInt16();
            var forcePositionSequence = reader.ReadUInt16();

            message = new GameActionJump(extent, velocity, position, instanceSequence, serverControlSequence, teleportSequence, forcePositionSequence);

            return !reader.Failed;
        }
    }
}
