namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// What the client knows of one of its plugins, in answer to the server's question. ACE has no handler for it.<para />
    /// retail: CM_Admin::Event_QueryPluginResponse
    /// </summary>
    /// <param name="Context">The number that came with the question.</param>
    public readonly record struct GameActionQueryPluginResponse(
        uint Context,
        bool Success,
        string PluginName,
        string PluginAuthor,
        string PluginEmail,
        string PluginWebpage) : IGameAction<GameActionQueryPluginResponse>
    {
        public static GameActionType ActionType => GameActionType.QueryPluginResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Context);
            writer.WriteUInt32((uint)(Success ? 1 : 0));
            writer.WriteString16(PluginName);
            writer.WriteString16(PluginAuthor);
            writer.WriteString16(PluginEmail);
            writer.WriteString16(PluginWebpage);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryPluginResponse message)
        {
            var context = reader.ReadUInt32();
            var success = reader.ReadUInt32() != 0;
            var pluginName = reader.ReadString16();
            var pluginAuthor = reader.ReadString16();
            var pluginEmail = reader.ReadString16();
            var pluginWebpage = reader.ReadString16();

            message = new GameActionQueryPluginResponse(context, success, pluginName, pluginAuthor, pluginEmail, pluginWebpage);

            return !reader.Failed;
        }
    }
}
