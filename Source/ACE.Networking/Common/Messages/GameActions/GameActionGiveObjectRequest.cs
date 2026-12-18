namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Gives an object to a creature or a player.
    /// </summary>
    /// <param name="Amount">How many of a stack.</param>
    public readonly record struct GameActionGiveObjectRequest(uint TargetId, uint ObjectId, int Amount) : IGameAction<GameActionGiveObjectRequest>
    {
        public static GameActionType ActionType => GameActionType.GiveObjectRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32(ObjectId);
            writer.WriteInt32(Amount);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionGiveObjectRequest message)
        {
            var targetId = reader.ReadUInt32();
            var objectId = reader.ReadUInt32();
            var amount = reader.ReadInt32();

            message = new GameActionGiveObjectRequest(targetId, objectId, amount);

            return !reader.Failed;
        }
    }
}
