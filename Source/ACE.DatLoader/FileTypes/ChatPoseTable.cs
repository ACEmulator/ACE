using ACE.DatLoader.Entity;
using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    [DatFileType(DatFileType.ChatPoseTable)]
    public class ChatPoseTable : FileType
    {
        public const uint FILE_ID = 0x0E000007;

        // Key is a emote command, value is the state you are enter into
        public Dictionary<string, string> ChatPoseHash { get; set; } = new Dictionary<string, string>();
        public ushort ChatPoseHashBucketSize { get; set; }

        // Key is the state, value are the strings that players see during the emote
        public Dictionary<string, ChatEmoteData> ChatEmoteHash { get; set; } = new Dictionary<string, ChatEmoteData>();
        public ushort ChatEmoteHashBucketSize { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            var totalObjects = reader.ReadUInt16();
            ChatPoseHashBucketSize = reader.ReadUInt16();
            for (int i = 0; i < totalObjects; i++)
            {
                string key = reader.ReadPString(); reader.AlignBoundary();
                string value = reader.ReadPString(); reader.AlignBoundary();
                ChatPoseHash.Add(key, value);
            }

            var totalEmoteObjects = reader.ReadUInt16();
            ChatEmoteHashBucketSize = reader.ReadUInt16();
            for (int i = 0; i < totalEmoteObjects; i++)
            {
                string key = reader.ReadPString(); reader.AlignBoundary();
                ChatEmoteData value = new ChatEmoteData();
                value.Unpack(reader);
                ChatEmoteHash.Add(key, value);
            }
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write((ushort)ChatPoseHash.Count);
            writer.Write(ChatPoseHashBucketSize);
            foreach (var kvp in ChatPoseHash)
            {
                writer.WritePString(kvp.Key); writer.AlignBoundary();
                writer.WritePString(kvp.Value); writer.AlignBoundary();
            }

            writer.Write((ushort)ChatEmoteHash.Count);
            writer.Write(ChatEmoteHashBucketSize);
            foreach (var kvp in ChatEmoteHash)
            {
                writer.WritePString(kvp.Key); writer.AlignBoundary();
                kvp.Value.Pack(writer);
            }
        }
    }
}
