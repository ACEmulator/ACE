using ACE.Server.Network.Structure;

using JumpMessage = ACE.Networking.Common.Messages.GameActions.GameActionJump;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionJump
    {
        [GameAction(GameActionType.Jump)]
        public static void Handle(Session session, in JumpMessage message)
        {
            if (!MovementValidation.IsValid(in message))
            {
                MovementValidation.LogInvalid(session, GameActionType.Jump);
                return;
            }

            var jumpPack = new JumpPack(in message);

            session.Player.HandleActionJump(jumpPack);

            if (session.Player.IsPlayerMovingTo)
                session.Player.StopExistingMoveToChains();

            if (session.Player.IsPlayerMovingTo2)
                session.Player.StopExistingMoveToChains2();
        }
    }
}
