namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Asks the client which plugins it runs. The client answers with the list. ACE never sends it.<para />
    /// retail: CM_Admin::DispatchUI_Recv_QueryPluginList
    /// </summary>
    /// <param name="Context">A number that comes back with the answer.</param>
    public readonly record struct GameEventAdminQueryPluginList(uint Context) : IGameEvent<GameEventAdminQueryPluginList>
    {
        public static GameEventType EventType => GameEventType.AdminQueryPluginList;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Context);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAdminQueryPluginList message)
        {
            var context = reader.ReadUInt32();

            message = new GameEventAdminQueryPluginList(context);

            return !reader.Failed;
        }
    }
}
