using ACE.Networking.Common.Messages.GameEvents;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Who may enter a house has changed, as retail servers sent it: a message of its own.
    /// Today's ACE.Server sends the same fields as a game event (<see cref="GameEventHouseUpdateRestrictions"/>).
    /// The retail client takes both the same way.<para />
    /// retail: CM_House::DispatchUI_Recv_UpdateRestrictions, UIQueueManager::HandleOrderingForBlob
    /// </summary>
    /// <param name="Sequence">The number of the change, for the client to drop one that comes late.</param>
    /// <param name="ObjectId">The house.</param>
    public readonly record struct GameMessageHouseUpdateRestrictions(
        byte Sequence,
        uint ObjectId,
        HouseRestrictions Restrictions) : IGameMessage<GameMessageHouseUpdateRestrictions>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.HouseUpdateRestrictions;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            Restrictions.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageHouseUpdateRestrictions message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var restrictions = HouseRestrictions.Read(ref reader);

            message = new GameMessageHouseUpdateRestrictions(sequence, objectId, restrictions);

            return !reader.Failed;
        }
    }
}
