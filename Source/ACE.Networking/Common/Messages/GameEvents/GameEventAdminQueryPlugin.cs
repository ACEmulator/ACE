namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Asks the client about one of its plugins. ACE never sends it.<para />
    /// retail: CM_Admin::DispatchUI_Recv_QueryPlugin
    /// </summary>
    /// <param name="Context">A number that comes back with the answer.</param>
    public readonly record struct GameEventAdminQueryPlugin(uint Context, string PluginName) : IGameEvent<GameEventAdminQueryPlugin>
    {
        public static GameEventType EventType => GameEventType.AdminQueryPlugin;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Context);
            writer.WriteString16(PluginName);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAdminQueryPlugin message)
        {
            var context = reader.ReadUInt32();
            var pluginName = reader.ReadString16();

            message = new GameEventAdminQueryPlugin(context, pluginName);

            return !reader.Failed;
        }
    }
}
