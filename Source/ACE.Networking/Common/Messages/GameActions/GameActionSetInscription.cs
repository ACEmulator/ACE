namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Writes on an object.
    /// </summary>
    public readonly record struct GameActionSetInscription(uint ObjectId, string Text) : IGameAction<GameActionSetInscription>
    {
        public static GameActionType ActionType => GameActionType.SetInscription;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetInscription message)
        {
            var objectId = reader.ReadUInt32();
            var text = reader.ReadString16();

            message = new GameActionSetInscription(objectId, text);

            return !reader.Failed;
        }
    }
}
