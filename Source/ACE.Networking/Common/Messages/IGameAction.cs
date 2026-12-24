namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// A game action: what a player in the world asks of the server, under the opcode <see cref="GameMessageOpcode.GameAction"/>.
    /// </summary>
    public interface IGameAction<TSelf> : IMessageBody<TSelf> where TSelf : IGameAction<TSelf>
    {
        static abstract GameActionType ActionType { get; }
    }
}
