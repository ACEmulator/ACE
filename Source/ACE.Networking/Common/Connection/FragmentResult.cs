namespace ACE.Networking.Common.Connection
{
    public enum FragmentResult
    {
        /// <summary>
        /// The fragment was kept. Its message is not complete yet.
        /// </summary>
        Incomplete,

        /// <summary>
        /// The fragment completed its message.
        /// </summary>
        Complete,

        /// <summary>
        /// The fragment can't be used: it is there already, or it doesn't fit the message that it belongs to.
        /// </summary>
        Ignored,

        /// <summary>
        /// The fragment starts a message that goes over one of the assembler's limits. It was not kept.
        /// </summary>
        OverLimit
    }
}
