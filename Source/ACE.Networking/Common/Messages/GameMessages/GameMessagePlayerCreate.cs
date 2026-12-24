namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Tells the client which object is the player's character, before the object itself is sent.
    /// </summary>
    public readonly record struct GameMessagePlayerCreate(uint ObjectId) : IGameMessage<GameMessagePlayerCreate>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PlayerCreate;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePlayerCreate message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameMessagePlayerCreate(objectId);

            return !reader.Failed;
        }
    }
}
