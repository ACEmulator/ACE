using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The client's answer to the question of which iterations of the dat files it has.<para />
    /// retail: DDD_InterrogationResponseMessage
    /// </summary>
    public readonly record struct GameMessageDDDInterrogationResponse(
        uint ClientLanguage,
        IReadOnlyList<DatIterationList> IterationsWithKeys,
        IReadOnlyList<DatIterationList> IterationsWithoutKeys,
        uint Flags) : IGameMessage<GameMessageDDDInterrogationResponse>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_InterrogationResponse;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ClientLanguage);
            writer.WriteList(IterationsWithKeys);
            writer.WriteList(IterationsWithoutKeys);
            writer.WriteUInt32(Flags);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDInterrogationResponse message)
        {
            var clientLanguage = reader.ReadUInt32();
            var iterationsWithKeys = reader.ReadList<DatIterationList>();
            var iterationsWithoutKeys = reader.ReadList<DatIterationList>();
            var flags = reader.ReadUInt32();

            message = new GameMessageDDDInterrogationResponse(clientLanguage, iterationsWithKeys, iterationsWithoutKeys, flags);

            return !reader.Failed;
        }
    }
}
