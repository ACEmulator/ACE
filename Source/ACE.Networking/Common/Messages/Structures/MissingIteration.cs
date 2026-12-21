using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// An update of one of the dat files that the client does not have, with the files that the update changed.<para />
    /// retail: MissingIteration::Serialize
    /// </summary>
    /// <param name="FileType">0 for the portal file, 1 for the cell and the language files.</param>
    /// <param name="FileId">1 for the portal file, 2 for the cell file, 3 for the language file.</param>
    /// <param name="Iteration">The number of the update.</param>
    /// <param name="IdsToDownload">The files that the client has to ask for.</param>
    /// <param name="IdsToPurge">The files that the client has to delete: it makes them again itself.</param>
    public readonly record struct MissingIteration(
        int FileType,
        int FileId,
        uint Iteration,
        IReadOnlyList<uint> IdsToDownload,
        IReadOnlyList<uint> IdsToPurge) : IMessageStructure<MissingIteration>
    {
        public static int MinSize => 20;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(FileType);
            writer.WriteInt32(FileId);
            writer.WriteUInt32(Iteration);
            writer.WriteUInt32List(IdsToDownload);
            writer.WriteUInt32List(IdsToPurge);
        }

        public static MissingIteration Read(ref MessageReader reader)
        {
            var fileType = reader.ReadInt32();
            var fileId = reader.ReadInt32();
            var iteration = reader.ReadUInt32();
            var idsToDownload = reader.ReadUInt32List();
            var idsToPurge = reader.ReadUInt32List();

            return new MissingIteration(fileType, fileId, iteration, idsToDownload, idsToPurge);
        }
    }
}
