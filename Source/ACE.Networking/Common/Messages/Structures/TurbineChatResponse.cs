namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The answer to a request to say something in a chat room.
    /// </summary>
    /// <param name="ContextId">The number that the client gave its request.</param>
    /// <param name="ResponseId">How the request named its room: 1 by name, 2 by id.</param>
    /// <param name="MethodId">The same again.</param>
    /// <param name="Result">Zero when the text was passed on.</param>
    public readonly record struct TurbineChatResponse(uint ContextId, uint ResponseId, uint MethodId, int Result) : IMessageStructure<TurbineChatResponse>
    {
        public static int MinSize => 16;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ContextId);
            writer.WriteUInt32(ResponseId);
            writer.WriteUInt32(MethodId);
            writer.WriteInt32(Result);
        }

        public static TurbineChatResponse Read(ref MessageReader reader)
        {
            var contextId = reader.ReadUInt32();
            var responseId = reader.ReadUInt32();
            var methodId = reader.ReadUInt32();
            var result = reader.ReadInt32();

            return new TurbineChatResponse(contextId, responseId, methodId, result);
        }
    }
}
