namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object plays a script of effects from the dat files.<para />
    /// retail: CM_Physics::DispatchSB_PlayScriptID
    /// </summary>
    /// <param name="ScriptId">The id of the script's dat file.</param>
    public readonly record struct GameMessagePlayScriptId(uint ObjectId, uint ScriptId) : IGameMessage<GameMessagePlayScriptId>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PlayScriptId;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(ScriptId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePlayScriptId message)
        {
            var objectId = reader.ReadUInt32();
            var scriptId = reader.ReadUInt32();

            message = new GameMessagePlayScriptId(objectId, scriptId);

            return !reader.Failed;
        }
    }
}
