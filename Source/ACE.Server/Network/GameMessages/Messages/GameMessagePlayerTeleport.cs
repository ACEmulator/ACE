using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePlayerTeleport;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePlayerTeleport : GameMessage
    {
        public GameMessagePlayerTeleport(Player player)
            : base(GameMessageOpcode.PlayerTeleport, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                player.Sequences.GetNextSequenceValue(Sequence.SequenceType.ObjectTeleport))))
        {
        }
    }
}
