using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageTurbineChat;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageTurbineChat : GameMessage
    {
        // Unique ID? Both ID's always match. These numbers change between 0x000B0000 - 0x000B00FF I think.
        private const uint TargetId = 0x000B00B5;

        /// <param name="chatNetworkBlobType">An event or a response. Requests come from the client only.</param>
        /// <param name="channel">The channel number of an event, and the context id of a response.</param>
        public GameMessageTurbineChat(ChatNetworkBlobType chatNetworkBlobType, ChatNetworkBlobDispatchType chatNetworkBlobDispatchType, uint channel, string senderName, string message, uint senderID, ChatType chatType)
            : base(GameMessageOpcode.TurbineChat, GameMessageGroup.LoginQueue, BuildMessage(new Definition
            {
                DispatchType = chatNetworkBlobDispatchType,
                TargetType = 1,
                TargetId = TargetId,
                TransportType = 1,
                TransportId = TargetId,
                Event = chatNetworkBlobType == ChatNetworkBlobType.NETBLOB_EVENT_BINARY ? new TurbineChatEvent(channel, senderName, message, senderID, 0, chatType) : null,
                Response = chatNetworkBlobType == ChatNetworkBlobType.NETBLOB_RESPONSE_BINARY ? new TurbineChatResponse(channel, 2, 2, 0) : null,
            }))
        {
        }
    }
}
