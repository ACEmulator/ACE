namespace ACE.Networking.Common.Messages
{
    public enum DispatchResult
    {
        /// <summary>
        /// The message was read and its handler ran.
        /// </summary>
        Handled,

        /// <summary>
        /// Nothing is registered for the message's kind.
        /// </summary>
        NoHandler,

        /// <summary>
        /// The message is too short, or holds what its kind can't. Its handler did not run.
        /// </summary>
        Malformed,
    }
}
