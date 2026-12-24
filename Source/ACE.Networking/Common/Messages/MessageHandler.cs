namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Handles a message that was read whole and is well formed.
    /// </summary>
    /// <param name="context">What the message arrived for: the application's session, most often.</param>
    public delegate void MessageHandler<TContext, TMessage>(TContext context, in TMessage message);
}
