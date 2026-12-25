using ACE.Common.Extensions;

using SetInscriptionMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetInscription;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// This method processes the Game Action (F7B1) Writing_SetInscription (0x00BF) and calls
    /// the HandleActionSetInscription method on the player object. Og II
    /// </summary>
    public static class GameActionSetInscription
    {
        [GameAction(GameActionType.SetInscription)]
        public static void Handle(Session session, in SetInscriptionMessage message)
        {
            uint objectGuid = message.ObjectId;
            string inscriptionText = message.Text;

            session.Player.HandleActionSetInscription(objectGuid, inscriptionText);
        }
    }
}
