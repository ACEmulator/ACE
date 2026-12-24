using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request for their allegiance failed. ACE never sends it.<para />
    /// retail: CM_Allegiance::DispatchUI_AllegianceUpdateAborted
    /// </summary>
    public readonly record struct GameEventAllegianceUpdateAborted(WeenieError Error) : IGameEvent<GameEventAllegianceUpdateAborted>
    {
        public static GameEventType EventType => GameEventType.AllegianceUpdateAborted;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAllegianceUpdateAborted message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventAllegianceUpdateAborted(error);

            return !reader.Failed;
        }
    }
}
