namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The plugins that the client runs, in answer to the server's question. ACE has no handler for it.<para />
    /// retail: CM_Admin::Event_QueryPluginListResponse
    /// </summary>
    /// <param name="Context">The number that came with the question.</param>
    public readonly record struct GameActionQueryPluginListResponse(uint Context, string PluginList) : IGameAction<GameActionQueryPluginListResponse>
    {
        public static GameActionType ActionType => GameActionType.QueryPluginListResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Context);
            writer.WriteString16(PluginList);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryPluginListResponse message)
        {
            var context = reader.ReadUInt32();
            var pluginList = reader.ReadString16();

            message = new GameActionQueryPluginListResponse(context, pluginList);

            return !reader.Failed;
        }
    }
}
