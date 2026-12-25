using ACE.Entity.Enum;
using ACE.Server.Network.Enum;
using ACE.Server.Network.GameMessages;

using FriendsOldMessage = ACE.Networking.Common.Messages.GameMessages.GameMessageFriendsOld;

namespace ACE.Server.Network.Handlers
{
    public static class FriendsOldHandler
    {
        [GameMessage(GameMessageOpcode.FriendsOld, SessionState.WorldConnected)]
        public static void FriendsOld(Session session, in FriendsOldMessage message)
        {
            ChatPacket.SendServerMessage(session, "That command is not used in the emulator.", ChatMessageType.Broadcast);
        }
    }
}