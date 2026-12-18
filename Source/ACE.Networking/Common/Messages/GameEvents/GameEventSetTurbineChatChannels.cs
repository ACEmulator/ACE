namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The ids of the chat rooms that the player can talk in.
    /// </summary>
    public readonly record struct GameEventSetTurbineChatChannels(
        uint Allegiance,
        uint General,
        uint Trade,
        uint Lfg,
        uint Roleplay,
        uint Olthoi,
        uint Society,
        uint SocietyCelestialHand,
        uint SocietyEldrytchWeb,
        uint SocietyRadiantBlood) : IGameEvent<GameEventSetTurbineChatChannels>
    {
        public static GameEventType EventType => GameEventType.SetTurbineChatChannels;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Allegiance);
            writer.WriteUInt32(General);
            writer.WriteUInt32(Trade);
            writer.WriteUInt32(Lfg);
            writer.WriteUInt32(Roleplay);
            writer.WriteUInt32(Olthoi);
            writer.WriteUInt32(Society);
            writer.WriteUInt32(SocietyCelestialHand);
            writer.WriteUInt32(SocietyEldrytchWeb);
            writer.WriteUInt32(SocietyRadiantBlood);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventSetTurbineChatChannels message)
        {
            var allegiance = reader.ReadUInt32();
            var general = reader.ReadUInt32();
            var trade = reader.ReadUInt32();
            var lfg = reader.ReadUInt32();
            var roleplay = reader.ReadUInt32();
            var olthoi = reader.ReadUInt32();
            var society = reader.ReadUInt32();
            var societyCelestialHand = reader.ReadUInt32();
            var societyEldrytchWeb = reader.ReadUInt32();
            var societyRadiantBlood = reader.ReadUInt32();

            message = new GameEventSetTurbineChatChannels(allegiance, general, trade, lfg, roleplay, olthoi, society, societyCelestialHand, societyEldrytchWeb, societyRadiantBlood);

            return !reader.Failed;
        }
    }
}
