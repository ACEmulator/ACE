using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageDDDErrorMessage;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDDDErrorMessage : GameMessage
    {
        public GameMessageDDDErrorMessage(uint resourceType, uint dataId, uint errorType)
            : base(GameMessageOpcode.DDD_ErrorMessage, GameMessageGroup.DatabaseQueue, BuildMessage(new Definition(resourceType, dataId, errorType)))
        {
        }
    }
}
