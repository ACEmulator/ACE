namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What is written on an object.
    /// </summary>
    public readonly record struct GameEventGetInscriptionResponse(
        uint ObjectId,
        string Inscription,
        uint ScribeId,
        string ScribeName,
        string ScribeAccount) : IGameEvent<GameEventGetInscriptionResponse>
    {
        public static GameEventType EventType => GameEventType.GetInscriptionResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteString16(Inscription);
            writer.WriteUInt32(ScribeId);
            writer.WriteString16(ScribeName);
            writer.WriteString16(ScribeAccount);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventGetInscriptionResponse message)
        {
            var objectId = reader.ReadUInt32();
            var inscription = reader.ReadString16();
            var scribeId = reader.ReadUInt32();
            var scribeName = reader.ReadString16();
            var scribeAccount = reader.ReadString16();

            message = new GameEventGetInscriptionResponse(objectId, inscription, scribeId, scribeName, scribeAccount);

            return !reader.Failed;
        }
    }
}
