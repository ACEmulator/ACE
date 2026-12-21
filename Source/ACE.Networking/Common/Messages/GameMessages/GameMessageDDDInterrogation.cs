using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the client which iterations of the dat files it has.<para />
    /// retail: DDD_InterrogationMessage
    /// </summary>
    public readonly record struct GameMessageDDDInterrogation(
        uint ServersRegion,
        uint NameRuleLanguage,
        uint ProductId,
        IReadOnlyList<uint> SupportedLanguages) : IGameMessage<GameMessageDDDInterrogation>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_Interrogation;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ServersRegion);
            writer.WriteUInt32(NameRuleLanguage);
            writer.WriteUInt32(ProductId);
            writer.WriteUInt32List(SupportedLanguages);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDInterrogation message)
        {
            var serversRegion = reader.ReadUInt32();
            var nameRuleLanguage = reader.ReadUInt32();
            var productId = reader.ReadUInt32();
            var supportedLanguages = reader.ReadUInt32List();

            message = new GameMessageDDDInterrogation(serversRegion, nameRuleLanguage, productId, supportedLanguages);

            return !reader.Failed;
        }
    }
}
