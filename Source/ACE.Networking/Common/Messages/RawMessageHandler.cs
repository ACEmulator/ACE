using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Handles a message of a kind that has no definition, as its bytes.
    /// </summary>
    /// <param name="fields">The message after its header. It is valid during the call only.</param>
    public delegate void RawMessageHandler<TContext>(TContext context, ReadOnlySpan<byte> fields);
}
