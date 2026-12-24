using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Who may enter a house has changed.
    /// </summary>
    /// <param name="Sequence">The number of the change, for the client to drop one that comes late.</param>
    /// <param name="ObjectId">The house.</param>
    public readonly record struct GameEventHouseUpdateRestrictions(
        byte Sequence,
        uint ObjectId,
        HouseRestrictions Restrictions) : IGameEvent<GameEventHouseUpdateRestrictions>
    {
        public static GameEventType EventType => GameEventType.HouseUpdateRestrictions;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            Restrictions.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventHouseUpdateRestrictions message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var restrictions = HouseRestrictions.Read(ref reader);

            message = new GameEventHouseUpdateRestrictions(sequence, objectId, restrictions);

            return !reader.Failed;
        }
    }
}
