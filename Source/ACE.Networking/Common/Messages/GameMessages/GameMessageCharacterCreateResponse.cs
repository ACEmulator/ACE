using System;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The answer to a new character, and to the restoring of a deleted one, which has the same number: with the character when it went well.<para />
    /// retail: CPlayerSystem::Handle_CharGenVerificationResponse
    /// </summary>
    /// <param name="Character">The character for the character list. Sent with Ok, and with no other response.</param>
    public readonly record struct GameMessageCharacterCreateResponse(CharacterGenerationVerificationResponse Response, CharacterIdentity? Character)
        : IGameMessage<GameMessageCharacterCreateResponse>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterCreateResponse;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        /// <exception cref="InvalidOperationException">Ok without a character, or a character with another response.</exception>
        public void Write(ref MessageWriter writer)
        {
            if ((Response == CharacterGenerationVerificationResponse.Ok) != (Character != null))
                throw new InvalidOperationException("A character is sent with Ok, and with no other response.");

            writer.WriteUInt32((uint)Response);

            if (Character != null)
                Character.GetValueOrDefault().Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterCreateResponse message)
        {
            var response = (CharacterGenerationVerificationResponse)reader.ReadUInt32();
            var character = response == CharacterGenerationVerificationResponse.Ok ? CharacterIdentity.Read(ref reader) : (CharacterIdentity?)null;

            message = new GameMessageCharacterCreateResponse(response, character);

            return !reader.Failed;
        }
    }
}
