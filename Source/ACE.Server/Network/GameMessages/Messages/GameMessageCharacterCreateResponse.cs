using ACE.Entity;
using ACE.Server.Network.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterCreateResponse;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterCreateResponse : GameMessage
    {
        public GameMessageCharacterCreateResponse(CharacterGenerationVerificationResponse response, ObjectGuid guid, string charName)
            : base(GameMessageOpcode.CharacterCreateResponse, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                (ACE.Networking.Common.Messages.CharacterGenerationVerificationResponse)(uint)response,
                response == CharacterGenerationVerificationResponse.Ok ? new ACE.Networking.Common.Messages.Structures.CharacterIdentity(guid.Full, charName, 0) : null)))
        {
        }
    }
}
