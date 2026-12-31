using System;
using System.Numerics;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;
using ACE.DatLoader;
using ACE.Entity;
using ACE.Physics.Common;

using AutonomousPositionMessage = ACE.Networking.Common.Messages.GameActions.GameActionAutonomousPosition;
using JumpMessage = ACE.Networking.Common.Messages.GameActions.GameActionJump;
using MoveToStateMessage = ACE.Networking.Common.Messages.GameActions.GameActionMoveToState;

namespace ACE.Server.Network.GameAction
{
    /// <summary>
    /// Whether what a client says about its movement can be true at all. The physics relies on it, and does not check it again.<para />
    /// The limits are wide of what retail clients send: none of 1.5 million messages in captures is outside them. The largest speed is 1.5, and the most actions 6.
    /// </summary>
    public static class MovementValidation
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public const float MaxSpeed = 10.0f;

        public const int MaxActions = 31;

        /// <summary>
        /// How far a rotation may be from upright, and from a length of one.
        /// </summary>
        private const float RotationTolerance = 0.01f;

        public static bool IsValid(in MoveToStateMessage message)
        {
            return IsValidSpeed(message.State.ForwardSpeed)
                && IsValidSpeed(message.State.SidestepSpeed)
                && IsValidSpeed(message.State.TurnSpeed)
                && message.State.Commands.Count <= MaxActions
                && IsValid(message.Position);
        }

        public static bool IsValid(in AutonomousPositionMessage message)
        {
            return IsValid(message.Position);
        }

        /// <summary>
        /// No object moves faster than MaxVelocity, and no jump comes near it: 21 m/s up and 18 m/s along are the most, whatever the skills.
        /// The position is left out: the server does not use it.
        /// </summary>
        public static bool IsValid(in JumpMessage message)
        {
            return float.IsFinite(message.Extent) && message.Velocity.LengthSquared() <= PhysicsGlobals.MaxVelocitySquared;
        }

        public static bool IsValid(in WorldPosition position)
        {
            return IsValidCell(position.Cell) && IsFinite(position.Frame.Origin) && IsValidRotation(position.Frame.Orientation);
        }

        /// <summary>
        /// Writes a message that is not valid to the log. The caller drops it.
        /// </summary>
        public static void LogInvalid(Session session, GameActionType type)
        {
            log.LogWarning("Received invalid movement from account: {AccountId}:{Account}, player: {Name}, opcode: 0x{Opcode:X4}:{Opcode2}", session.AccountId, session.Account, session.Player?.Name, (int)type, type);
        }

        private static bool IsValidCell(uint cell)
        {
            // the map has 255 landblocks a side
            if (cell >> 24 == 0xFF || ((cell >> 16) & 0xFF) == 0xFF)
                return false;

            var low = cell & 0xFFFF;

            if (low < 0x100)
                return low >= 1 && low <= 0x40;

            // 0xFFFE and 0xFFFF are the landblock's own files
            return low < 0xFFFE && DatManager.CellDat.AllFiles.ContainsKey(cell);
        }

        // a client that sends no speed means the normal one
        private static bool IsValidSpeed(float? speed)
        {
            return speed == null || Math.Abs(speed.Value) <= MaxSpeed;
        }

        private static bool IsValidRotation(Quaternion rotation)
        {
            return Math.Abs(rotation.X) <= RotationTolerance
                && Math.Abs(rotation.Y) <= RotationTolerance
                && Math.Abs(rotation.LengthSquared() - 1.0f) <= RotationTolerance;
        }

        private static bool IsFinite(Vector3 vector)
        {
            return float.IsFinite(vector.X) && float.IsFinite(vector.Y) && float.IsFinite(vector.Z);
        }
    }
}
