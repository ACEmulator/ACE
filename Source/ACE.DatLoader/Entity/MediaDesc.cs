using ACE.Entity.Enum;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ACE.DatLoader.Entity
{
    public class MediaDesc : IUnpackable, IPackable
    {
        public MediaType Type { get; set; }

        // We could break all these properties into MediaDesc inherted types...but as this is just for reference, this is easier.
        public string FileName { get; set; }
        public bool StretchToFullScreen { get; set; }

        public uint File { get; set; }

        public float Duration { get; set; }
        public uint DrawMode { get; set; }
        public List<uint> Frames { get; set; }
        public uint JumpItemIndex { get; set; }

        public uint XHotspot { get; set; }
        public uint YHotspot { get; set; }
        public uint MessageId { get; set; }
        public float Probability { get; set; }

        public float MinDuration { get; set; }
        public float MaxDuration { get; set; }
        public uint SType { get; set; }
        public uint StateId { get; set; }
        public float StartAlpha { get; set; }
        public float EndAlpha { get; set; }


        public virtual void Unpack(BinaryReader reader)
        {
            Type = (MediaType)reader.ReadUInt32();

            reader.ReadUInt32(); // Type again, which is read in the MediaType below...
            switch (Type)
            {
                case MediaType.Movie:
                    FileName = reader.ReadPString(1);
                    StretchToFullScreen = reader.ReadBoolean();
                    break;
                case MediaType.Alpha:
                    File = reader.ReadUInt32();
                    break;
                case MediaType.Animation:
                    Duration = reader.ReadSingle();
                    DrawMode = reader.ReadUInt32();
                    var numFrames = reader.ReadUInt32();
                    Frames = new List<uint>();
                    for(var i =0; i < numFrames; i++)
                    {
                        Frames.Add(reader.ReadUInt32());
                    }
                    break;
                case MediaType.Cursor:
                    File = reader.ReadUInt32();
                    XHotspot = reader.ReadUInt32();
                    YHotspot = reader.ReadUInt32();
                    break;
                case MediaType.Image:
                    File = reader.ReadUInt32();
                    DrawMode = reader.ReadUInt32();
                    break;
                case MediaType.Jump:
                    JumpItemIndex = reader.ReadUInt32();
                    Probability = reader.ReadSingle();
                    break;
                case MediaType.Message:
                    MessageId = reader.ReadUInt32();
                    Probability = reader.ReadSingle();
                    break;
                case MediaType.Pause:
                    MinDuration = reader.ReadSingle();
                    MaxDuration = reader.ReadSingle();
                    break;
                case MediaType.Sound:
                    File = reader.ReadUInt32();
                    SType = reader.ReadUInt32();
                    break;
                case MediaType.State:
                    StateId = reader.ReadUInt32();
                    Probability = reader.ReadSingle();
                    break;
                case MediaType.Fade:
                    StartAlpha = reader.ReadSingle();
                    EndAlpha = reader.ReadSingle();
                    Duration = reader.ReadSingle();
                    break;
            }
        }

        public virtual void Pack(BinaryWriter writer)
        {
            writer.Write((uint)Type);

            writer.Write((uint)Type); // The file holds the type twice
            switch (Type)
            {
                case MediaType.Movie:
                    writer.WritePString(FileName, 1);
                    writer.Write(StretchToFullScreen);
                    break;
                case MediaType.Alpha:
                    writer.Write(File);
                    break;
                case MediaType.Animation:
                    writer.Write(Duration);
                    writer.Write(DrawMode);
                    writer.Write((uint)Frames.Count);
                    foreach (var frame in Frames)
                        writer.Write(frame);
                    break;
                case MediaType.Cursor:
                    writer.Write(File);
                    writer.Write(XHotspot);
                    writer.Write(YHotspot);
                    break;
                case MediaType.Image:
                    writer.Write(File);
                    writer.Write(DrawMode);
                    break;
                case MediaType.Jump:
                    writer.Write(JumpItemIndex);
                    writer.Write(Probability);
                    break;
                case MediaType.Message:
                    writer.Write(MessageId);
                    writer.Write(Probability);
                    break;
                case MediaType.Pause:
                    writer.Write(MinDuration);
                    writer.Write(MaxDuration);
                    break;
                case MediaType.Sound:
                    writer.Write(File);
                    writer.Write(SType);
                    break;
                case MediaType.State:
                    writer.Write(StateId);
                    writer.Write(Probability);
                    break;
                case MediaType.Fade:
                    writer.Write(StartAlpha);
                    writer.Write(EndAlpha);
                    writer.Write(Duration);
                    break;
            }
        }
    }
}
