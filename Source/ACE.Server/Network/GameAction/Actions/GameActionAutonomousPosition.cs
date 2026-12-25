using System;

using ACE.Entity;
using ACE.Server.Entity;

using AutonomousPositionMessage = ACE.Networking.Common.Messages.GameActions.GameActionAutonomousPosition;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAutonomousPosition
    {
        /// <summary>
        /// Sent every ~1 second by the client when a player is moving,
        /// with the latest position from the client
        /// </summary>
        [GameAction(GameActionType.AutonomousPosition)]
        public static void Handle(Session session, in AutonomousPositionMessage message)
        {
            //Console.WriteLine($"{session.Player.Name}.AutoPos");

            if (!MovementValidation.IsValid(in message))
            {
                MovementValidation.LogInvalid(session, GameActionType.AutonomousPosition);
                return;
            }

            var position = message.Position.ReceivedPosition();

            session.Player.LastContact = message.Contact;   // TRUE if player is currently on ground

            if (session.Player.LastContact)
                session.Player.LastGroundPos = position;

            if (!session.Player.Teleporting)
                session.Player.SetRequestedLocation(position);
        }
    }
}
