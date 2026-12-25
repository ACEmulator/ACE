using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageSetStackSize;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSetStackSize : GameMessage
    {
        public GameMessageSetStackSize(WorldObject worldObject)
            : base(GameMessageOpcode.SetStackSize, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyInt, PropertyInt.StackSize)[0],
                worldObject.Guid.Full,
                (uint)(worldObject.StackSize ?? 0),
                (uint)(worldObject.Value ?? 0))))
        {
        }
    }
}
