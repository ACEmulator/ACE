using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object that the client is to know of from now on: one in the world near the player, or one that the player carries.<para />
    /// retail: SmartBox::HandleCreateObject
    /// </summary>
    public readonly record struct GameMessageObjectCreate(uint ObjectId, ObjectAppearance Appearance, PhysicsDescription Physics, WeenieDescription Weenie)
        : IGameMessage<GameMessageObjectCreate>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ObjectCreate;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);

            Appearance.Write(ref writer);
            Physics.Write(ref writer);
            Weenie.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageObjectCreate message)
        {
            var objectId = reader.ReadUInt32();
            var appearance = ObjectAppearance.Read(ref reader);
            var physics = PhysicsDescription.Read(ref reader);
            var weenie = WeenieDescription.Read(ref reader);

            message = new GameMessageObjectCreate(objectId, appearance, physics, weenie);

            return !reader.Failed;
        }
    }
}
