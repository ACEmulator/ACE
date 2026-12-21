using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The client's dat files are behind: the updates that they lack, before the server sends the files.<para />
    /// retail: DDD_BeginDDDMessage::Serialize
    /// </summary>
    /// <param name="DataExpected">The size of all that the server is going to send, in bytes.</param>
    public readonly record struct GameMessageDDDBeginDDD(uint DataExpected, IReadOnlyList<MissingIteration> MissingIterations) : IGameMessage<GameMessageDDDBeginDDD>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_BeginDDD;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(DataExpected);
            writer.WriteList(MissingIterations);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDBeginDDD message)
        {
            var dataExpected = reader.ReadUInt32();
            var missingIterations = reader.ReadList<MissingIteration>();

            message = new GameMessageDDDBeginDDD(dataExpected, missingIterations);

            return !reader.Failed;
        }
    }
}
