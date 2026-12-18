using System;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A file for one of the client's dat files: one that an update changed, or one that the client asked for.<para />
    /// retail: DDD_DataMessage::Serialize, Cache_Pack_t::SerializeOrWindow
    /// </summary>
    /// <param name="FileType">0 for the portal file, 1 for the cell and the language files.</param>
    /// <param name="FileId">1 for the portal file, 2 for the cell file, 3 for the language file.</param>
    /// <param name="ResourceType">The kind of file that the data is.</param>
    /// <param name="DataId">The id of the file that the data is.</param>
    /// <param name="Iteration">The number of the update that the file is of.</param>
    /// <param name="Version">The version of the data's format. ACE sends 3.</param>
    /// <param name="Data">The file as the dat file holds it.</param>
    public readonly record struct GameMessageDDDDataMessage(
        int FileType,
        int FileId,
        uint ResourceType,
        uint DataId,
        uint Iteration,
        bool IsCompressed,
        int Version,
        ReadOnlyMemory<byte> Data) : IGameMessage<GameMessageDDDDataMessage>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_DataMessage;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(FileType);
            writer.WriteInt32(FileId);
            writer.WriteUInt32(ResourceType);
            writer.WriteUInt32(DataId);
            writer.WriteUInt32(Iteration);
            writer.WriteByte((byte)(IsCompressed ? 1 : 0));
            writer.WriteInt32(Version);

            // The length counts itself
            writer.WriteUInt32((uint)Data.Length + 4);
            writer.WriteBytes(Data.Span);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDDataMessage message)
        {
            var fileType = reader.ReadInt32();
            var fileId = reader.ReadInt32();
            var resourceType = reader.ReadUInt32();
            var dataId = reader.ReadUInt32();
            var iteration = reader.ReadUInt32();
            var isCompressed = reader.ReadByte() != 0;
            var version = reader.ReadInt32();
            var length = reader.ReadUInt32();

            if (length < 4)
                reader.Fail();

            var data = reader.ReadBytes(reader.CheckCount(length - 4, 1));

            message = new GameMessageDDDDataMessage(fileType, fileId, resourceType, dataId, iteration, isCompressed, version, data);

            return !reader.Failed;
        }
    }
}
