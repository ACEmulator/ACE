using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Salvages things with a salvaging tool.
    /// </summary>
    /// <param name="Items">The things to salvage.</param>
    public readonly record struct GameActionCreateTinkeringTool(uint ToolId, IReadOnlyList<uint> Items) : IGameAction<GameActionCreateTinkeringTool>
    {
        public static GameActionType ActionType => GameActionType.CreateTinkeringTool;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ToolId);
            writer.WriteUInt32List(Items);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionCreateTinkeringTool message)
        {
            var toolId = reader.ReadUInt32();
            var items = reader.ReadUInt32List();

            message = new GameActionCreateTinkeringTool(toolId, items);

            return !reader.Failed;
        }
    }
}
