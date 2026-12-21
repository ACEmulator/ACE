namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// A game event: what a server tells one player, under the opcode <see cref="GameMessageOpcode.GameEvent"/>.
    /// </summary>
    public interface IGameEvent<TSelf> : IMessageBody<TSelf> where TSelf : IGameEvent<TSelf>
    {
        static abstract GameEventType EventType { get; }
    }
}
