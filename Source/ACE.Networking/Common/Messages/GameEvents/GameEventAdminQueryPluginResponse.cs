namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What a player's client answered about one of its plugins, for the admin who asked. ACE never sends it.<para />
    /// retail: CM_Admin::DispatchUI_Recv_QueryPluginResponse
    /// </summary>
    public readonly record struct GameEventAdminQueryPluginResponse(
        string PlayerName,
        string PluginName,
        string PluginAuthor,
        string PluginEmail,
        string PluginWebpage) : IGameEvent<GameEventAdminQueryPluginResponse>
    {
        public static GameEventType EventType => GameEventType.AdminQueryPluginResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(PlayerName);
            writer.WriteString16(PluginName);
            writer.WriteString16(PluginAuthor);
            writer.WriteString16(PluginEmail);
            writer.WriteString16(PluginWebpage);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAdminQueryPluginResponse message)
        {
            var playerName = reader.ReadString16();
            var pluginName = reader.ReadString16();
            var pluginAuthor = reader.ReadString16();
            var pluginEmail = reader.ReadString16();
            var pluginWebpage = reader.ReadString16();

            message = new GameEventAdminQueryPluginResponse(playerName, pluginName, pluginAuthor, pluginEmail, pluginWebpage);

            return !reader.Failed;
        }
    }
}
