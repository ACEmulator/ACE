using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;
using ACE.Networking.Common.Sequence;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateVital : GameMessage
    {
        public GameMessagePrivateUpdateVital(WorldObject worldObject, CreatureVital creatureVital)
            : base(GameMessageOpcode.PrivateUpdateVital, GameMessageGroup.UIQueue, 25)
        {
            Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdateAttribute2ndLevel, creatureVital.Vital));

            Writer.Write((uint)creatureVital.Vital);
            Writer.Write(creatureVital.Ranks);
            Writer.Write(creatureVital.StartingValue);
            Writer.Write(creatureVital.ExperienceSpent);
            Writer.Write(creatureVital.Current);
        }
    }
}
