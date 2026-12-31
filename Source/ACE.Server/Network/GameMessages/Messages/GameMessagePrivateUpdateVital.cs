using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdateVital;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateVital : GameMessage
    {
        public GameMessagePrivateUpdateVital(WorldObject worldObject, CreatureVital creatureVital)
            : base(GameMessageOpcode.PrivateUpdateVital, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute2ndLevel, creatureVital.Vital)[0],
                creatureVital.Vital,
                creatureVital.Ranks,
                creatureVital.StartingValue,
                creatureVital.ExperienceSpent,
                creatureVital.Current)))
        {
        }
    }
}
