namespace ACE.Networking.Server
{
    public enum MessageOrder
    {
        /// <summary>
        /// The message is the next one. It is to be handled now, and then the ones that <see cref="InboundMessageOrderer.TryTakeNext"/> gives.
        /// </summary>
        Next,

        /// <summary>
        /// The message came early. A copy of it is kept until its turn.
        /// </summary>
        Held,

        /// <summary>
        /// The message has been handled already, or a copy of it is being held.
        /// </summary>
        Ignored,

        /// <summary>
        /// The message came early, and there is no room to hold it. It was not kept.
        /// </summary>
        OverLimit
    }
}
