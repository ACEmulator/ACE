using ACE.Entity.Enum;
using ACE.Server.Network.GameMessages.Messages;

using SetSingleCharacterOptionMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetSingleCharacterOption;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetSingleCharacterOption
    {
        [GameAction(GameActionType.SetSingleCharacterOption)]
        public static void Handle(Session session, in SetSingleCharacterOptionMessage message)
        {
            var option = message.Option;
            var optionValue = message.Value;

            switch (option)
            {
                case CharacterOption.AppearOffline:
                    session.Player.SetAppearOffline(optionValue);
                    break;
                case CharacterOption.AutomaticallyAcceptFellowshipRequests:
                    session.Player.SetCharacterOption(CharacterOption.AutomaticallyAcceptFellowshipRequests, optionValue);
                    break;
                case CharacterOption.IgnoreFellowshipRequests:
                    session.Player.SetCharacterOption(CharacterOption.IgnoreFellowshipRequests, optionValue);
                    break;
                case CharacterOption.ShowYourCloak:
                    session.Player.SetCharacterOption(CharacterOption.ShowYourCloak, optionValue);
                    session.Player.EnqueueBroadcast(new GameMessageObjDescEvent(session.Player));
                    break;
                case CharacterOption.ShowYourHelmOrHeadGear:
                    session.Player.SetCharacterOption(CharacterOption.ShowYourHelmOrHeadGear, optionValue);
                    session.Player.EnqueueBroadcast(new GameMessageObjDescEvent(session.Player));
                    break;

                case CharacterOption.ListenToAllegianceChat:
                case CharacterOption.ListenToGeneralChat:
                case CharacterOption.ListenToLFGChat:
                case CharacterOption.ListenToRoleplayChat:
                case CharacterOption.ListenToSocietyChat:
                case CharacterOption.ListenToTradeChat:
                    var channelName = option.ToString().Replace("ListenTo", "").Replace("Chat", "");
                    session.Player.SetCharacterOption(option, optionValue);
                    if (optionValue)
                        session.Player.JoinTurbineChatChannel(channelName);
                    else
                        session.Player.LeaveTurbineChatChannel(channelName);
                    break;

                default:
                    session.Player.SetCharacterOption(option, optionValue);
                    break;
            }
        }
    }
}
