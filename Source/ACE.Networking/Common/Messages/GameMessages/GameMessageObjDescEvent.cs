using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// How an object looks now: for a character, after it puts something on or takes it off.<para />
    /// retail: SmartBox::HandleObjDescEvent
    /// </summary>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="AppearanceSequence">The number of this change among the object's changes of appearance, so that one that arrives late isn't applied.</param>
    public readonly record struct GameMessageObjDescEvent(uint ObjectId, ObjectAppearance Appearance, ushort InstanceSequence, ushort AppearanceSequence)
        : IGameMessage<GameMessageObjDescEvent>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ObjDescEvent;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);

            Appearance.Write(ref writer);

            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(AppearanceSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageObjDescEvent message)
        {
            var objectId = reader.ReadUInt32();
            var appearance = ObjectAppearance.Read(ref reader);
            var instanceSequence = reader.ReadUInt16();
            var appearanceSequence = reader.ReadUInt16();

            message = new GameMessageObjDescEvent(objectId, appearance, instanceSequence, appearanceSequence);

            return !reader.Failed;
        }
    }
}
