using ACE.Entity.Enum;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ACE.DatLoader.Entity
{
    public class ElementDesc : StateDesc
    {
        public uint UiReadOrder { get; set; }

        // Enum names for these are in EnumMapper 0x2200001B (UIElementID)
        public uint ElementId { get; set; } 
        public uint Type { get; set; }
        public uint BaseElement { get; set; }
        public uint BaseLayout { get; set; }
        public uint DefaultState { get; set; }

        public uint X { get; set; }
        public uint Y { get; set; }
        public uint Width { get; set; }
        public uint Height { get; set; }
        public uint ZLevel { get; set; }
        public uint LeftEdge { get; set; }
        public uint TopEdge { get; set; }
        public uint RightEdge { get; set; }
        public uint BottomEdge { get; set; }

        public Dictionary<uint, StateDesc> States { get; set; } = new Dictionary<uint, StateDesc>();
        public byte StatesBucketSizeIndex { get; set; }
        public Dictionary<uint, ElementDesc> Children { get; set; } = new Dictionary<uint, ElementDesc>();
        public byte ChildrenBucketSizeIndex { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            base.Unpack(reader);
            UnpackElementDesc(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            base.Pack(writer);

            writer.Write(UiReadOrder);
            writer.Write(ElementId);
            writer.Write(Type);
            writer.Write(BaseElement);
            writer.Write(BaseLayout);
            writer.Write(DefaultState);

            if ((UiIncorporationFlags & IncorporationFlags.X) != 0)
                writer.Write(X);

            if ((UiIncorporationFlags & IncorporationFlags.Y) != 0)
                writer.Write(Y);

            if ((UiIncorporationFlags & IncorporationFlags.Width) != 0)
                writer.Write(Width);

            if ((UiIncorporationFlags & IncorporationFlags.Height) != 0)
                writer.Write(Height);

            if ((UiIncorporationFlags & IncorporationFlags.ZLevel) != 0)
                writer.Write(ZLevel);

            writer.Write(LeftEdge);
            writer.Write(TopEdge);
            writer.Write(RightEdge);
            writer.Write(BottomEdge);

            writer.Write(StatesBucketSizeIndex);
            States.PackSmartArray(writer);

            writer.Write(ChildrenBucketSizeIndex);
            Children.PackSmartArray(writer);
        }

        public void UnpackElementDesc(BinaryReader reader)
        {
            UiReadOrder = reader.ReadUInt32();
            ElementId = reader.ReadUInt32();
            Type = reader.ReadUInt32();
            BaseElement = reader.ReadUInt32();
            BaseLayout = reader.ReadUInt32();
            DefaultState = reader.ReadUInt32();

            if ((UiIncorporationFlags & IncorporationFlags.X) != 0)
                X = reader.ReadUInt32();
            if ((UiIncorporationFlags & IncorporationFlags.Y) != 0)
                Y = reader.ReadUInt32();
            if ((UiIncorporationFlags & IncorporationFlags.Width) != 0)
                Width = reader.ReadUInt32();
            if ((UiIncorporationFlags & IncorporationFlags.Height) != 0)
                Height = reader.ReadUInt32();
            if ((UiIncorporationFlags & IncorporationFlags.ZLevel) != 0)
                ZLevel = reader.ReadUInt32();

            LeftEdge = reader.ReadUInt32();
            TopEdge = reader.ReadUInt32();
            RightEdge = reader.ReadUInt32();
            BottomEdge = reader.ReadUInt32();

            StatesBucketSizeIndex = reader.ReadByte();
            var totalObjects = reader.ReadCompressedUInt32();
            for (int i = 0; i < totalObjects; i++)
            {
                var key = reader.ReadUInt32();

                var item = new StateDesc();
                item.Unpack(reader);
                States.Add(key, item);
            }

            ChildrenBucketSizeIndex = reader.ReadByte();
            var totalChildren = reader.ReadCompressedUInt32();
            for (int i = 0; i < totalChildren; i++)
            {
                var key = reader.ReadUInt32();

                var item = new ElementDesc();
                item.Unpack(reader);
                Children.Add(key, item);
            }

        }
    }
}
