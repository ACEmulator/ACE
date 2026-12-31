using ACE.Networking.Common.Messages.Structures;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterCreateResponse;
using Response = ACE.Networking.Common.Messages.CharacterGenerationVerificationResponse;

namespace ACE.Server.Network.GameMessages.Messages
{
    /// <summary>
    /// The same message as GameMessageCharacterCreateResponse with Ok.
    /// </summary>
    public class GameMessageCharacterRestore : GameMessage
    {
        public GameMessageCharacterRestore(uint objectGuid, string name, uint secondsDisabled)
            : base(GameMessageOpcode.CharacterRestoreResponse, GameMessageGroup.UIQueue, BuildMessage(new Definition(Response.Ok, new CharacterIdentity(objectGuid, name, secondsDisabled))))
        {
        }
    }
}
