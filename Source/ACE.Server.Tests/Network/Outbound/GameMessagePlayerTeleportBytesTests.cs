using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePlayerTeleportBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Player player = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002000u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PlayerTeleport, Writer =>
                {
                    Writer.Write(player.Sequences.GetNextSequence(Sequence.SequenceType.ObjectTeleport));
                    Writer.Align();
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Player player = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002000u);
                return new GameMessagePlayerTeleport(player);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
