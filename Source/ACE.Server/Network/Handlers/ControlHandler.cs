using ACE.Server.Network.Enum;
using ACE.Server.Network.GameMessages;

using ForceObjectDescSendMessage = ACE.Networking.Common.Messages.GameMessages.GameMessageForceObjectDescSend;

namespace ACE.Server.Network.Handlers
{
    public static class ControlHandler
    {
        [GameMessage(GameMessageOpcode.ForceObjectDescSend, SessionState.WorldConnected)]
        public static void ControlResponse(Session session, in ForceObjectDescSendMessage message)
        {
            var itemGuid = message.ObjectId;
            session.Player.HandleActionForceObjDescSend(itemGuid);
        }
    }
}
