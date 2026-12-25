using ACE.Server.Managers;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageDDDInterrogation;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDDDInterrogation : GameMessage
    {
        // Invalid, English
        private static readonly uint[] supportedLanguages = { 0, 1 };

        public GameMessageDDDInterrogation()
            : base(GameMessageOpcode.DDD_Interrogation, GameMessageGroup.DatabaseQueue, Build())
        {
        }

        private static byte[] Build()
        {
            uint productID = 0x1;
            if (PropertyManager.GetBool("allow_highres_dat").Item)
                productID |= 0x4;

            return BuildMessage(new Definition(1, 1, productID, supportedLanguages));
        }
    }
}
