using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object that the client knows of, described again from the start, for when more of it has changed than the smaller updates can say.<para />
    /// retail: SmartBox::HandleUpdateObject
    /// </summary>
    public readonly record struct GameMessageUpdateObject(uint ObjectId, ObjectAppearance Appearance, PhysicsDescription Physics, WeenieDescription Weenie)
        : IGameMessage<GameMessageUpdateObject>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.UpdateObject;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);

            Appearance.Write(ref writer);
            Physics.Write(ref writer);
            Weenie.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageUpdateObject message)
        {
            var objectId = reader.ReadUInt32();
            var appearance = ObjectAppearance.Read(ref reader);
            var physics = PhysicsDescription.Read(ref reader);
            var weenie = WeenieDescription.Read(ref reader);

            message = new GameMessageUpdateObject(objectId, appearance, physics, weenie);

            return !reader.Failed;
        }
    }
}
