using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The iterations of one of the client's dat files: the numbers of the updates that the file has had.<para />
    /// retail: PTaggedIterationList, CMostlyConsecutiveIntSet
    /// </summary>
    /// <param name="FileType">0 for the portal file, 1 for the cell and the language files.</param>
    /// <param name="FileId">1 for the portal file, 2 for the cell file, 3 for the language file.</param>
    /// <param name="Count">How many iterations the set has.</param>
    /// <param name="Set">
    /// The iterations as they are sent: a number is one iteration, and a negative number is the length of a run, negated, with the run's first number after it.
    /// </param>
    public readonly record struct DatIterationList(int FileType, int FileId, int Count, IReadOnlyList<int> Set) : IMessageStructure<DatIterationList>
    {
        public static int MinSize => 12;

        /// <summary>
        /// A file that has every iteration from 1 up to a count, which is what a client that is up to date has.
        /// </summary>
        public static DatIterationList UpTo(int fileType, int fileId, int count)
        {
            return new DatIterationList(fileType, fileId, count, count > 0 ? new[] { -count, 1 } : System.Array.Empty<int>());
        }

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(FileType);
            writer.WriteInt32(FileId);
            writer.WriteInt32(Count);

            var length = Set?.Count ?? 0;

            for (var i = 0; i < length; i++)
                writer.WriteInt32(Set[i]);
        }

        /// <summary>
        /// The set has no length of its own: it ends when its numbers add up to the count. One that doesn't add up to it fails the reader.
        /// </summary>
        public static DatIterationList Read(ref MessageReader reader)
        {
            var fileType = reader.ReadInt32();
            var fileId = reader.ReadInt32();
            var count = reader.ReadInt32();

            var set = new List<int>();
            long counted = 0;

            while (counted < count && !reader.Failed)
            {
                var number = reader.ReadInt32();

                // The length of a run counts for all of the run but its first number, which follows
                counted += number < 0 ? -(long)number - 1 : 1;

                set.Add(number);
            }

            if (counted != count)
                reader.Fail();

            return new DatIterationList(fileType, fileId, count, set);
        }
    }
}
