using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageObjectDelete;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDeleteObject : GameMessage
    {
        public GameMessageDeleteObject(WorldObject worldObject)
            : base(GameMessageOpcode.ObjectDelete, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                worldObject.Guid.Full,
                worldObject.Sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance))))
        {
        }
    }
}
