using System;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;

using SetCharacterOptionsMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetCharacterOptions;

namespace ACE.Server.Network.GameAction.Actions
{
    // NOTE: The client doesn't send this packet if the only options that were changed are normally called in the GameActionSetSingleCharacterOption packet.
    // For example, if the user selects/unselects "Auto Repeat Attacks", the GameActionSetSingleCharacterOption packet is sent. Then if the user clicks on Apply
    // this packet (GameActionSetCharacterOptions) will not be sent.
    // On the other hand, if the user selects/unselects "Auto Repeat Attacks", then selects/unselects "Disable Most Weather Effects" (this won't trigger the SetSingleCharacterOption packet),
    // then clicks Apply, this packet (GameActionSetCharacterOptions) WILL be sent.
    // The options that trigger a GameActionSetSingleCharacterOption packet are denoted by having a value set (as in <enum_field> = <val>) in the CharacterOptions enum.

    public static class GameActionSetCharacterOptions
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        [GameAction(GameActionType.SetCharacterOptions)]
        public static void Handle(Session session, in SetCharacterOptionsMessage message)
        {
            if (!session.Player.FirstEnterWorldDone)
            {
                // if a player is stuck in pink bubble state during login,
                // and they press the 'logout' button before first entering world,
                // their client will have not registered their character options from the server yet,
                // and their client will send the default character options upon clicking the logout button,
                // overwriting their custom options on the server with the defaults. this code avoids that situation

                log.LogWarning("{Name} sent GameAction 0x1A1 - SetCharacterOptions before FirstEnterWorldDone, ignoring...", session.Player.Name);
                return;
            }

            // The shortcuts, the spell bars, the components and the spell book's filters come with messages of their own when they change, so what this one says of them is not used.
            var options = message.Options;

            session.Player.SetCharacterOptions1((int)options.Options1);

            if (options.Options2 != null)
                session.Player.SetCharacterOptions2((int)options.Options2.Value);

            // Window / UI Layout, Opacity, etc
            if (!options.GameplayOptions.IsEmpty)
                session.Player.SetCharacterGameplayOptions(PadGameplayOptions(options.GameplayOptions.Span));
        }

        /// <summary>
        /// The definition gives the gameplay options without the padding that the client sends after them. They are kept with it:
        /// the player's description sends the kept bytes back as they are, and what follows them there has to start at a multiple of 4.
        /// </summary>
        public static byte[] PadGameplayOptions(ReadOnlySpan<byte> gameplayOptions)
        {
            var padded = new byte[(gameplayOptions.Length + 3) & ~3];

            gameplayOptions.CopyTo(padded);

            return padded;
        }
    }
}
